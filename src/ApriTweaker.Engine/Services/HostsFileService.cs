using System.Net;
using System.Text;

namespace ApriTweaker.Engine.Services;

public sealed record HostsEntry(string IpAddress, string HostName, string Comment, bool IsTelemetryManaged = false);

public sealed class HostsFileService : IDisposable
{
    private const string BeginMarker = "# >>> ApriTweaker Telemetry Block >>>";
    private const string EndMarker = "# <<< ApriTweaker Telemetry Block <<<";

    private static readonly string[] TelemetryDomains =
    [
        "vortex.data.microsoft.com",
        "vortex-win.data.microsoft.com",
        "telecommand.telemetry.microsoft.com",
        "oca.telemetry.microsoft.com",
        "sqm.telemetry.microsoft.com",
        "watson.telemetry.microsoft.com",
        "redir.metaservices.microsoft.com",
        "choice.microsoft.com",
        "df.telemetry.microsoft.com",
        "reports.wes.df.telemetry.microsoft.com",
        "services.wes.df.telemetry.microsoft.com",
        "telemetry.microsoft.com",
        "telemetry.urs.microsoft.com",
        "settings-sandbox.data.microsoft.com",
        "v10.events.data.microsoft.com",
        "v20.events.data.microsoft.com",
        "ads.msn.com",
        "adnexus.net"
    ];

    private readonly string _hostsPath;
    private readonly string _backupPath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public HostsFileService(string? hostsPathOverride = null, string? backupDirOverride = null)
    {
        var sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
        _hostsPath = hostsPathOverride ?? Path.Combine(sys32, "drivers", "etc", "hosts");
        var backupRoot = backupDirOverride ?? Path.Combine(AppDataPaths.GetRootDirectory(), "Backups");
        _backupPath = Path.Combine(backupRoot, "hosts.baseline.bak");
    }

    public async Task<(IReadOnlyList<HostsEntry> Entries, bool HasTelemetryBlock)> ReadAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_hostsPath)) return ([], false);

            var lines = await File.ReadAllLinesAsync(_hostsPath, Encoding.UTF8, ct).ConfigureAwait(false);
            var entries = new List<HostsEntry>();
            var inManagedBlock = false;
            var hasBlock = false;

            foreach (var raw in lines)
            {
                var trimmed = raw.Trim();
                if (trimmed == BeginMarker)
                {
                    inManagedBlock = true;
                    hasBlock = true;
                    continue;
                }
                if (trimmed == EndMarker)
                {
                    inManagedBlock = false;
                    continue;
                }
                if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith('#')) continue;

                var commentIdx = trimmed.IndexOf('#');
                var comment = commentIdx >= 0 ? trimmed[(commentIdx + 1)..].Trim() : string.Empty;
                var mainPart = (commentIdx >= 0 ? trimmed[..commentIdx] : trimmed).Trim();
                var parts = mainPart.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    for (var i = 1; i < parts.Length; i++)
                    {
                        entries.Add(new HostsEntry(parts[0], parts[i], comment, inManagedBlock));
                    }
                }
            }

            return (entries, hasBlock);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task AddEntryAsync(string ip, string hostName, string comment = "", CancellationToken ct = default)
    {
        var cleanIp = ip?.Trim() ?? string.Empty;
        var cleanHost = hostName?.Trim() ?? string.Empty;
        if (!IPAddress.TryParse(cleanIp, out _))
        {
            throw new ArgumentException("Укажите корректный IPv4 или IPv6 адрес.");
        }
        if (string.IsNullOrWhiteSpace(cleanHost)
            || cleanHost.IndexOfAny([' ', '\t', '#', '\r', '\n']) >= 0)
        {
            throw new ArgumentException("Укажите корректное доменное имя без пробелов и спецсимволов.");
        }
        var cleanComment = (comment ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();

        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            EnsureBaselineBackup();
            var existing = File.Exists(_hostsPath)
                ? (await File.ReadAllLinesAsync(_hostsPath, Encoding.UTF8, ct).ConfigureAwait(false)).ToList()
                : [];

            var line = string.IsNullOrWhiteSpace(cleanComment)
                ? $"{cleanIp}\t{cleanHost}"
                : $"{cleanIp}\t{cleanHost} # {cleanComment}";
            existing.Add(line);

            await WriteAllLinesSafeAsync(existing, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RemoveEntryAsync(HostsEntry entry, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_hostsPath)) return;
            EnsureBaselineBackup();

            var lines = (await File.ReadAllLinesAsync(_hostsPath, Encoding.UTF8, ct).ConfigureAwait(false)).ToList();
            var updated = new List<string>(lines.Count);
            var removedOne = false;
            var inManaged = false;

            foreach (var raw in lines)
            {
                var trimmed = raw.Trim();
                if (trimmed == BeginMarker) inManaged = true;
                else if (trimmed == EndMarker) inManaged = false;

                if (!removedOne && inManaged == entry.IsTelemetryManaged
                    && !string.IsNullOrWhiteSpace(trimmed) && !trimmed.StartsWith('#'))
                {
                    var commentIdx = trimmed.IndexOf('#');
                    var commentSuffix = commentIdx >= 0 ? $" #{trimmed[(commentIdx + 1)..]}" : string.Empty;
                    var mainPart = (commentIdx >= 0 ? trimmed[..commentIdx] : trimmed).Trim();
                    var parts = mainPart.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 2 && string.Equals(parts[0], entry.IpAddress, StringComparison.OrdinalIgnoreCase))
                    {
                        var remainingHosts = parts.Skip(1)
                            .Where(h => !string.Equals(h, entry.HostName, StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        if (remainingHosts.Count < parts.Length - 1)
                        {
                            removedOne = true;
                            if (remainingHosts.Count > 0)
                            {
                                updated.Add($"{parts[0]}\t{string.Join(" ", remainingHosts)}{commentSuffix}");
                            }
                            continue;
                        }
                    }
                }
                updated.Add(raw);
            }

            if (removedOne)
            {
                await WriteAllLinesSafeAsync(updated, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SetTelemetryBlockAsync(bool enable, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            EnsureBaselineBackup();
            var lines = File.Exists(_hostsPath)
                ? (await File.ReadAllLinesAsync(_hostsPath, Encoding.UTF8, ct).ConfigureAwait(false)).ToList()
                : [];

            var cleaned = new List<string>(lines.Count);
            var inside = false;
            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                if (trimmed == BeginMarker)
                {
                    inside = true;
                    continue;
                }
                if (trimmed == EndMarker)
                {
                    inside = false;
                    continue;
                }
                if (!inside) cleaned.Add(line);
            }

            if (enable)
            {
                if (cleaned.Count > 0 && !string.IsNullOrWhiteSpace(cleaned[^1]))
                {
                    cleaned.Add(string.Empty);
                }
                cleaned.Add(BeginMarker);
                foreach (var domain in TelemetryDomains)
                {
                    cleaned.Add($"0.0.0.0\t{domain}");
                }
                cleaned.Add(EndMarker);
            }

            await WriteAllLinesSafeAsync(cleaned, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<bool> RestoreBaselineAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_backupPath)) return false;
            var lines = await File.ReadAllLinesAsync(_backupPath, Encoding.UTF8, ct).ConfigureAwait(false);
            var safeLines = ValidateBaselineLines(lines);
            await WriteAllLinesSafeAsync(safeLines, ct).ConfigureAwait(false);
            return true;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static List<string> ValidateBaselineLines(string[] lines)
    {
        var result = new List<string>(lines.Length);
        foreach (var raw in lines)
        {
            if (raw.IndexOf('\0') >= 0)
            {
                throw new InvalidDataException("Файл hosts.baseline.bak содержит недопустимые управляющие символы.");
            }
            var trimmed = raw.Trim();
            if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith('#'))
            {
                result.Add(raw);
                continue;
            }
            var commentIdx = trimmed.IndexOf('#');
            var mainPart = (commentIdx >= 0 ? trimmed[..commentIdx] : trimmed).Trim();
            var parts = mainPart.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || !IPAddress.TryParse(parts[0], out _))
            {
                throw new InvalidDataException($"Файл hosts.baseline.bak поврежден: '{trimmed}'.");
            }
            result.Add(raw);
        }
        return result;
    }

    public void Dispose() => _gate.Dispose();

    private void EnsureBaselineBackup()
    {
        if (File.Exists(_backupPath) || !File.Exists(_hostsPath)) return;
        var dir = Path.GetDirectoryName(_backupPath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
        File.Copy(_hostsPath, _backupPath, overwrite: false);
    }

    private Task WriteAllLinesSafeAsync(IEnumerable<string> lines, CancellationToken ct)
    {
        var content = string.Join(Environment.NewLine, lines);
        if (!string.IsNullOrEmpty(content))
        {
            content += Environment.NewLine;
        }
        return AtomicJsonHelper.WriteAllTextAtomicAsync(_hostsPath, content, ct);
    }
}
