using System.Globalization;
using System.Text;
using System.Text.Json;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Engine.Services;

public sealed class CrashDiagnosticsService : ICrashDiagnosticsService
{
    private readonly ICommandRunner _runner;
    private readonly string _minidumpDir;

    public CrashDiagnosticsService(ICommandRunner runner, string? minidumpDirectoryOverride = null)
    {
        _runner = runner;
        var winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        _minidumpDir = minidumpDirectoryOverride ?? Path.Combine(string.IsNullOrWhiteSpace(winDir) ? @"C:\Windows" : winDir, "Minidump");
    }

    public async Task<IReadOnlyList<CrashEventEntry>> GetRecentCrashEventsAsync(int maxCount = 50, CancellationToken ct = default)
    {
        var count = Math.Clamp(maxCount, 1, 200);
        var ps = $$"""
            $events = Get-WinEvent -FilterHashtable @{ LogName = 'System','Application'; Level = 1,2 } -MaxEvents {{count}} -ErrorAction SilentlyContinue | ForEach-Object {
                [PSCustomObject]@{
                    Timestamp = $_.TimeCreated.ToUniversalTime().ToString('o')
                    LogName = $_.LogName
                    Level = if ($_.Level -eq 1) { 'Critical' } else { 'Error' }
                    EventId = [int]$_.Id
                    ProviderName = $_.ProviderName
                    Message = if ($_.Message) { $_.Message } else { '' }
                }
            }
            @($events) | ConvertTo-Json -Depth 3 -Compress
            """;

        var (code, stdout, _) = await _runner.RunAsync(ps, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];
        return ParseEventsJson(stdout);
    }

    public static IReadOnlyList<CrashEventEntry> ParseEventsJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        var list = new List<CrashEventEntry>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    AddCrashEvent(el, list);
                }
            }
            else if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                AddCrashEvent(doc.RootElement, list);
            }
        }
        catch
        {
            // Ignore malformed JSON.
        }
        return list;
    }

    private static void AddCrashEvent(JsonElement el, List<CrashEventEntry> list)
    {
        var tsStr = el.TryGetProperty("Timestamp", out var ts) && ts.ValueKind == JsonValueKind.String ? ts.GetString() : null;
        var timestamp = DateTimeOffset.TryParse(tsStr, out var parsedTs) ? parsedTs : DateTimeOffset.UtcNow;
        var log = el.TryGetProperty("LogName", out var ln) && ln.ValueKind == JsonValueKind.String ? ln.GetString() ?? "System" : "System";
        var level = el.TryGetProperty("Level", out var lv) && lv.ValueKind == JsonValueKind.String ? lv.GetString() ?? "Error" : "Error";
        var id = el.TryGetProperty("EventId", out var eid) && eid.ValueKind == JsonValueKind.Number && eid.TryGetInt32(out var n) ? n : 0;
        var provider = el.TryGetProperty("ProviderName", out var pr) && pr.ValueKind == JsonValueKind.String ? pr.GetString() ?? "Unknown" : "Unknown";
        var msg = el.TryGetProperty("Message", out var ms) && ms.ValueKind == JsonValueKind.String ? ms.GetString() ?? "" : "";
        msg = msg.Replace("\r\n", " ").Replace('\n', ' ').Trim();
        if (msg.Length > 500) msg = msg[..497] + "...";

        list.Add(new CrashEventEntry(timestamp, log, level, id, provider, msg));
    }

    public Task<IReadOnlyList<MinidumpInfo>> GetMinidumpsAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<MinidumpInfo>>(() =>
        {
            if (!Directory.Exists(_minidumpDir)) return [];
            var result = new List<MinidumpInfo>();
            try
            {
                foreach (var file in Directory.EnumerateFiles(_minidumpDir, "*.dmp"))
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        var fi = new FileInfo(file);
                        result.Add(new MinidumpInfo(fi.Name, fi.FullName, fi.CreationTimeUtc, fi.Length));
                    }
                    catch
                    {
                        // Skip unreadable dump files.
                    }
                }
            }
            catch
            {
                // Access denied to C:\Windows\Minidump when non-elevated.
            }
            return result.OrderByDescending(d => d.CreatedAt).ToList();
        }, ct);
    }

    public string BuildDiagnosticReportText(IEnumerable<CrashEventEntry> events, IEnumerable<MinidumpInfo> dumps)
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== ApriTweaker Crash & Event Diagnostic Report ===");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Generated: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
        sb.AppendLine();

        var dumpList = dumps.ToList();
        sb.AppendLine(CultureInfo.InvariantCulture, $"--- Minidump Files ({dumpList.Count}) ---");
        if (dumpList.Count == 0)
        {
            sb.AppendLine("No .dmp files found.");
        }
        else
        {
            foreach (var d in dumpList)
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"[{d.CreatedDisplay}] {d.FileName} ({d.SizeDisplay}) — {d.FullPath}");
            }
        }

        sb.AppendLine();
        var eventList = events.ToList();
        sb.AppendLine(CultureInfo.InvariantCulture, $"--- Recent Critical & Error Events ({eventList.Count}) ---");
        foreach (var e in eventList)
        {
            sb.AppendLine(CultureInfo.InvariantCulture, $"[{e.TimestampDisplay}] [{e.LogName}/{e.Level}] EventID={e.EventId} Source={e.ProviderName}");
            if (!string.IsNullOrWhiteSpace(e.Message))
            {
                sb.AppendLine(CultureInfo.InvariantCulture, $"    {e.Message}");
            }
        }

        return sb.ToString();
    }
}
