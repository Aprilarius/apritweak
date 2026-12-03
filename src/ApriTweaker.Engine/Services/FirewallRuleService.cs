using System.Text.Json;
using System.Text.RegularExpressions;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Engine.Services;

public sealed partial class FirewallRuleService : IFirewallRuleService
{
    public const string RulePrefix = "ApriTweaker_Block_";

    [GeneratedRegex(@"[^A-Za-z0-9._-]", RegexOptions.CultureInvariant)]
    private static partial Regex UnsafeRuleCharsRegex();

    private readonly ICommandRunner _runner;

    public FirewallRuleService(ICommandRunner runner)
    {
        _runner = runner;
    }

    public async Task<IReadOnlyList<AppFirewallRule>> GetManagedRulesAsync(CancellationToken ct = default)
    {
        var ps = $$"""
            $rules = Get-NetFirewallRule -DisplayName '{{RulePrefix}}*' -ErrorAction SilentlyContinue
            $rows = @()
            foreach ($r in $rules) {
                $app = (Get-NetFirewallApplicationFilter -AssociatedNetFirewallRule $r -ErrorAction SilentlyContinue | Select-Object -First 1).Program
                $rows += [PSCustomObject]@{
                    RuleName = $r.DisplayName
                    Direction = [string]$r.Direction
                    Enabled = ($r.Enabled -eq 'True' -or $r.Enabled -eq $true)
                    ProgramPath = if ($app) { $app } else { '' }
                }
            }
            @($rows) | ConvertTo-Json -Depth 3 -Compress
            """;

        var (code, stdout, _) = await _runner.RunAsync(ps, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];
        return ParseRulesJson(stdout);
    }

    public static IReadOnlyList<AppFirewallRule> ParseRulesJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        var list = new List<AppFirewallRule>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    AddRuleIfManaged(el, list);
                }
            }
            else if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                AddRuleIfManaged(doc.RootElement, list);
            }
        }
        catch
        {
            // Ignore malformed JSON.
        }
        return list.OrderBy(r => r.DisplayName, StringComparer.OrdinalIgnoreCase).ThenBy(r => r.Direction).ToList();
    }

    private static void AddRuleIfManaged(JsonElement el, List<AppFirewallRule> list)
    {
        var name = el.TryGetProperty("RuleName", out var rn) && rn.ValueKind == JsonValueKind.String ? rn.GetString() ?? "" : "";
        if (!name.StartsWith(RulePrefix, StringComparison.OrdinalIgnoreCase)) return;

        var program = el.TryGetProperty("ProgramPath", out var pp) && pp.ValueKind == JsonValueKind.String ? pp.GetString() ?? "" : "";
        var direction = el.TryGetProperty("Direction", out var dir) && dir.ValueKind == JsonValueKind.String ? dir.GetString() ?? "Outbound" : "Outbound";
        var enabled = el.TryGetProperty("Enabled", out var en) && en.ValueKind == JsonValueKind.True;
        var display = !string.IsNullOrWhiteSpace(program)
            ? Path.GetFileName(program)
            : name[RulePrefix.Length..];

        list.Add(new AppFirewallRule(name, display, program, direction, enabled));
    }

    public static string BuildSafeRuleBaseName(string executablePath)
    {
        var stem = Path.GetFileNameWithoutExtension(executablePath);
        var clean = UnsafeRuleCharsRegex().Replace(stem, "_");
        if (string.IsNullOrWhiteSpace(clean)) clean = "App";
        if (clean.Length > 48) clean = clean[..48];
        return $"{RulePrefix}{clean}";
    }

    public async Task<(bool Success, string Message)> BlockApplicationAsync(string executablePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(executablePath)
            || executablePath.IndexOfAny(['\r', '\n', '\0', '"']) >= 0
            || !Path.IsPathFullyQualified(executablePath)
            || !executablePath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
        {
            return (false, "Invalid executable (.exe) path.");
        }

        var fullPath = Path.GetFullPath(executablePath);
        if (!File.Exists(fullPath))
        {
            return (false, $"File not found: {fullPath}");
        }

        var baseName = BuildSafeRuleBaseName(fullPath);
        var outRule = $"{baseName}_Out";
        var inRule = $"{baseName}_In";

        // Idempotently clear any prior rules with the same managed names to avoid duplicates.
        _ = await _runner.RunExecutableAsync("netsh.exe", ["advfirewall", "firewall", "delete", "rule", $"name={outRule}"], ct: ct).ConfigureAwait(false);
        _ = await _runner.RunExecutableAsync("netsh.exe", ["advfirewall", "firewall", "delete", "rule", $"name={inRule}"], ct: ct).ConfigureAwait(false);

        var (outCode, outStd, outErr) = await _runner.RunExecutableAsync(
            "netsh.exe",
            ["advfirewall", "firewall", "add", "rule", $"name={outRule}", "dir=out", "action=block", $"program={fullPath}", "enable=yes"],
            ct: ct).ConfigureAwait(false);

        if (outCode != 0)
        {
            var msg = !string.IsNullOrWhiteSpace(outErr) ? outErr : outStd;
            return (false, $"Failed to add outbound firewall rule: {msg}");
        }

        var (inCode, inStd, inErr) = await _runner.RunExecutableAsync(
            "netsh.exe",
            ["advfirewall", "firewall", "add", "rule", $"name={inRule}", "dir=in", "action=block", $"program={fullPath}", "enable=yes"],
            ct: ct).ConfigureAwait(false);

        if (inCode != 0)
        {
            var msg = !string.IsNullOrWhiteSpace(inErr) ? inErr : inStd;
            return (false, $"Outbound blocked, inbound failed: {msg}");
        }

        return (true, $"Blocked {Path.GetFileName(fullPath)} (Inbound & Outbound).");
    }

    public async Task<(bool Success, string Message)> SetRuleEnabledAsync(string ruleName, bool enabled, CancellationToken ct = default)
    {
        if (!IsManagedRuleName(ruleName))
        {
            return (false, "Only ApriTweaker-managed firewall rules can be modified here.");
        }

        var (code, stdout, stderr) = await _runner.RunExecutableAsync(
            "netsh.exe",
            ["advfirewall", "firewall", "set", "rule", $"name={ruleName}", "new", $"enable={(enabled ? "yes" : "no")}"],
            ct: ct).ConfigureAwait(false);

        if (code != 0)
        {
            var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
            return (false, $"Failed to update rule: {detail}");
        }

        return (true, enabled ? $"Enabled {ruleName}" : $"Disabled {ruleName}");
    }

    public async Task<(bool Success, string Message)> RemoveApplicationRulesAsync(string ruleName, CancellationToken ct = default)
    {
        if (!IsManagedRuleName(ruleName))
        {
            return (false, "Only ApriTweaker-managed firewall rules can be removed here.");
        }

        var (code, stdout, stderr) = await _runner.RunExecutableAsync(
            "netsh.exe",
            ["advfirewall", "firewall", "delete", "rule", $"name={ruleName}"],
            ct: ct).ConfigureAwait(false);

        if (code != 0)
        {
            var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
            return (false, $"Failed to remove rule: {detail}");
        }

        return (true, $"Removed {ruleName}");
    }

    public static bool IsManagedRuleName(string? ruleName) =>
        !string.IsNullOrWhiteSpace(ruleName)
        && ruleName.StartsWith(RulePrefix, StringComparison.OrdinalIgnoreCase)
        && ruleName.IndexOfAny(['\r', '\n', '\0', '"']) < 0;
}
