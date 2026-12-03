using System.Text.Json;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Engine.Services;

public sealed class ScheduledTaskInspectorService : IScheduledTaskInspectorService
{
    private static readonly string[] ProtectedPathPrefixes =
    [
        @"\Microsoft\Windows\Windows Defender\",
        @"\Microsoft\Windows\BitLocker\",
        @"\Microsoft\Windows\SystemRestore\",
        @"\Microsoft\Windows\Wininit\",
        @"\Microsoft\Windows\Security\",
        @"\Microsoft\Windows\Plug and Play\"
    ];

    private static readonly string[] TelemetryKeywords =
    [
        "telemetry", "ceip", "appraiser", "customer experience", "feedback",
        "autochk", "diskdiagnostic", "maps", "nvidia", "adobe", "google", "edgeupdate", "onedrive"
    ];

    private readonly ICommandRunner _runner;

    public ScheduledTaskInspectorService(ICommandRunner runner)
    {
        _runner = runner;
    }

    public async Task<IReadOnlyList<ScheduledTaskItem>> GetTasksAsync(CancellationToken ct = default)
    {
        const string ps = """
            $rows = Get-ScheduledTask -ErrorAction SilentlyContinue | ForEach-Object {
                [PSCustomObject]@{
                    TaskPath = $_.TaskPath
                    TaskName = $_.TaskName
                    State = [string]$_.State
                    Author = if ($_.Author) { $_.Author } else { '' }
                }
            }
            @($rows) | ConvertTo-Json -Depth 3 -Compress
            """;

        var (code, stdout, _) = await _runner.RunAsync(ps, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];
        return ParseTasksJson(stdout);
    }

    public static bool IsProtectedTaskPath(string? taskPath)
    {
        if (string.IsNullOrWhiteSpace(taskPath)) return false;
        var norm = NormalizeTaskPath(taskPath);
        return ProtectedPathPrefixes.Any(p => norm.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    public static string NormalizeTaskPath(string taskPath)
    {
        var p = taskPath.Trim();
        if (!p.StartsWith('\\')) p = "\\" + p;
        if (!p.EndsWith('\\')) p += "\\";
        return p;
    }

    public static IReadOnlyList<ScheduledTaskItem> ParseTasksJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        var list = new List<ScheduledTaskItem>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    AddTaskItem(el, list);
                }
            }
            else if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                AddTaskItem(doc.RootElement, list);
            }
        }
        catch
        {
            // Ignore malformed JSON.
        }
        return list.OrderBy(t => t.TaskPath, StringComparer.OrdinalIgnoreCase)
            .ThenBy(t => t.TaskName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void AddTaskItem(JsonElement el, List<ScheduledTaskItem> list)
    {
        var rawPath = el.TryGetProperty("TaskPath", out var tp) && tp.ValueKind == JsonValueKind.String ? tp.GetString() ?? "\\" : "\\";
        var name = el.TryGetProperty("TaskName", out var tn) && tn.ValueKind == JsonValueKind.String ? tn.GetString() ?? "" : "";
        if (string.IsNullOrWhiteSpace(name)) return;

        var path = NormalizeTaskPath(rawPath);
        var state = el.TryGetProperty("State", out var st) && st.ValueKind == JsonValueKind.String ? st.GetString() ?? "Ready" : "Ready";
        var author = el.TryGetProperty("Author", out var au) && au.ValueKind == JsonValueKind.String ? au.GetString() ?? "" : "";
        var isEnabled = !state.Equals("Disabled", StringComparison.OrdinalIgnoreCase);
        var isProtected = IsProtectedTaskPath(path);
        var combined = $"{path}{name} {author}";
        var isThirdPartyOrTelemetry = !path.StartsWith(@"\Microsoft\Windows\", StringComparison.OrdinalIgnoreCase)
            || TelemetryKeywords.Any(k => combined.Contains(k, StringComparison.OrdinalIgnoreCase));

        list.Add(new ScheduledTaskItem(path, name, state, isEnabled, author, isThirdPartyOrTelemetry, isProtected));
    }

    public async Task<(bool Success, string Message)> SetTaskEnabledAsync(string taskPath, string taskName, bool enabled, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(taskName)) return (false, "Task name is empty.");
        var normPath = NormalizeTaskPath(taskPath);
        if (!enabled && IsProtectedTaskPath(normPath))
        {
            return (false, $"Protected system task cannot be disabled: {normPath}{taskName}");
        }

        var escapedPath = PowerShellHelper.EscapeSingleQuoted(normPath);
        var escapedName = PowerShellHelper.EscapeSingleQuoted(taskName);
        var verb = enabled ? "Enable-ScheduledTask" : "Disable-ScheduledTask";
        var cmd = $"{verb} -TaskPath '{escapedPath}' -TaskName '{escapedName}' -ErrorAction Stop | Out-Null";

        var (code, stdout, stderr) = await _runner.RunAsync(cmd, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (code != 0)
        {
            var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
            return (false, $"Failed to update task: {detail}");
        }

        return (true, enabled ? $"Enabled {taskName}" : $"Disabled {taskName}");
    }
}
