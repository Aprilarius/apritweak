using System.Diagnostics;
using System.Globalization;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Engine.Services;

public sealed class NetworkInspectorService : INetworkInspectorService
{
    private readonly ICommandRunner _runner;

    public NetworkInspectorService(ICommandRunner runner)
    {
        _runner = runner;
    }

    public async Task<IReadOnlyList<NetworkPortEntry>> GetActivePortsAsync(CancellationToken ct = default)
    {
        const string ps = """
            $procs = @{}
            foreach ($p in (Get-Process -ErrorAction SilentlyContinue)) {
                $path = $null
                try { $path = $p.Path } catch {}
                $procs[$p.Id] = @{ Name = $p.ProcessName; Path = $path }
            }
            $rows = @()
            foreach ($t in (Get-NetTCPConnection -ErrorAction SilentlyContinue)) {
                $pi = $procs[[int]$t.OwningProcess]
                $rows += [PSCustomObject]@{
                    Protocol = 'TCP'
                    LocalAddress = $t.LocalAddress
                    LocalPort = [int]$t.LocalPort
                    RemoteAddress = $t.RemoteAddress
                    RemotePort = [int]$t.RemotePort
                    State = [string]$t.State
                    ProcessId = [int]$t.OwningProcess
                    ProcessName = if ($pi) { $pi.Name } else { 'System' }
                    ExecutablePath = if ($pi) { $pi.Path } else { $null }
                }
            }
            foreach ($u in (Get-NetUDPEndpoint -ErrorAction SilentlyContinue)) {
                $pi = $procs[[int]$u.OwningProcess]
                $rows += [PSCustomObject]@{
                    Protocol = 'UDP'
                    LocalAddress = $u.LocalAddress
                    LocalPort = [int]$u.LocalPort
                    RemoteAddress = '*'
                    RemotePort = 0
                    State = 'Bound'
                    ProcessId = [int]$u.OwningProcess
                    ProcessName = if ($pi) { $pi.Name } else { 'System' }
                    ExecutablePath = if ($pi) { $pi.Path } else { $null }
                }
            }
            @($rows | Sort-Object LocalPort) | ConvertTo-Json -Depth 3 -Compress
            """;

        var (code, stdout, _) = await _runner.RunAsync(ps, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];
        return ParsePortsJson(stdout);
    }

    public static IReadOnlyList<NetworkPortEntry> ParsePortsJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        var list = new List<NetworkPortEntry>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    AddPortEntry(el, list);
                }
            }
            else if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                AddPortEntry(doc.RootElement, list);
            }
        }
        catch
        {
            // Ignore malformed JSON.
        }
        return list;
    }

    private static void AddPortEntry(JsonElement el, List<NetworkPortEntry> list)
    {
        var proto = GetString(el, "Protocol", "TCP");
        var localAddr = GetString(el, "LocalAddress", "0.0.0.0");
        var localPort = Math.Clamp(GetInt(el, "LocalPort"), 0, 65535);
        var remoteAddr = GetString(el, "RemoteAddress", "*");
        var remotePort = Math.Clamp(GetInt(el, "RemotePort"), 0, 65535);
        var state = GetString(el, "State", "Unknown");
        var pid = Math.Max(0, GetInt(el, "ProcessId"));
        var procName = GetString(el, "ProcessName", "System");
        var exePath = el.TryGetProperty("ExecutablePath", out var ep) && ep.ValueKind == JsonValueKind.String
            ? ep.GetString()
            : null;

        list.Add(new NetworkPortEntry(proto, localAddr, localPort, remoteAddr, remotePort, state, pid, procName, exePath));
    }

    public Task<IReadOnlyList<AdapterSummaryInfo>> GetAdapterSummariesAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<AdapterSummaryInfo>>(() =>
        {
            var result = new List<AdapterSummaryInfo>();
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                ct.ThrowIfCancellationRequested();
                if (nic.NetworkInterfaceType is NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel) continue;

                var props = nic.GetIPProperties();
                var ipv4 = props.UnicastAddresses
                    .FirstOrDefault(a => a.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString() ?? "—";
                var gw = props.GatewayAddresses
                    .FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork)?.Address.ToString() ?? "—";
                var dns = string.Join(", ", props.DnsAddresses.Select(d => d.ToString()));
                if (string.IsNullOrWhiteSpace(dns)) dns = "DHCP";

                var macBytes = nic.GetPhysicalAddress().GetAddressBytes();
                var mac = macBytes.Length > 0
                    ? string.Join("-", macBytes.Select(b => b.ToString("X2", CultureInfo.InvariantCulture)))
                    : "—";

                result.Add(new AdapterSummaryInfo(
                    nic.Name,
                    nic.Description,
                    nic.OperationalStatus.ToString(),
                    ipv4,
                    gw,
                    mac,
                    dns));
            }
            return result;
        }, ct);
    }

    public async Task<(bool Success, string Output)> RunPingAsync(string host, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default)
    {
        var safeHost = host?.Trim() ?? string.Empty;
        if (!SecurityGuard.IsValidHostOrIp(safeHost))
        {
            return (false, "Invalid host or IP address.");
        }

        var (code, stdout, stderr) = await _runner.RunExecutableAsync("ping.exe", ["-n", "4", safeHost], onOutput, ct).ConfigureAwait(false);
        var text = !string.IsNullOrWhiteSpace(stdout) ? stdout : stderr;
        return (code == 0, text);
    }

    public async Task<(bool Success, string Output)> RunTracerouteAsync(string host, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default)
    {
        var safeHost = host?.Trim() ?? string.Empty;
        if (!SecurityGuard.IsValidHostOrIp(safeHost))
        {
            return (false, "Invalid host or IP address.");
        }

        var (code, stdout, stderr) = await _runner.RunExecutableAsync("tracert.exe", ["-d", "-h", "20", "-w", "1500", safeHost], onOutput, ct).ConfigureAwait(false);
        var text = !string.IsNullOrWhiteSpace(stdout) ? stdout : stderr;
        return (code == 0, text);
    }

    public async Task<(bool Success, string Output)> TestTcpPortAsync(string host, int port, CancellationToken ct = default)
    {
        var safeHost = host?.Trim() ?? string.Empty;
        if (!SecurityGuard.IsValidHostOrIp(safeHost))
        {
            return (false, "Invalid host or IP address.");
        }
        if (!SecurityGuard.IsValidPort(port))
        {
            return (false, "Port must be between 1 and 65535.");
        }

        var sw = Stopwatch.StartNew();
        using var client = new TcpClient();
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(4));

        try
        {
            await client.ConnectAsync(safeHost, port, timeoutCts.Token).ConfigureAwait(false);
            sw.Stop();
            return (true, $"TCP {safeHost}:{port} — OPEN ({sw.ElapsedMilliseconds} ms)");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return (false, $"TCP {safeHost}:{port} — TIMEOUT (> 4000 ms)");
        }
        catch (Exception ex)
        {
            return (false, $"TCP {safeHost}:{port} — CLOSED / UNREACHABLE ({ex.Message})");
        }
    }

    public async Task<(bool Success, string Message)> ResetNetworkStackAsync(Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default)
    {
        var steps = new (string Exe, string[] Args)[]
        {
            ("ipconfig.exe", ["/flushdns"]),
            ("netsh.exe", ["winsock", "reset"]),
            ("netsh.exe", ["int", "ip", "reset"])
        };

        var errors = new StringBuilder();
        foreach (var (exe, args) in steps)
        {
            var (code, stdout, stderr) = await _runner.RunExecutableAsync(exe, args, onOutput, ct).ConfigureAwait(false);
            if (code != 0)
            {
                var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
                errors.AppendLine(CultureInfo.InvariantCulture, $"{exe}: {detail}");
            }
        }

        return errors.Length == 0
            ? (true, "Winsock, TCP/IP and DNS cache reset completed. Restart PC to finalize.")
            : (false, errors.ToString().Trim());
    }

    private static string GetString(JsonElement el, string prop, string fallback) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? fallback
            : fallback;

    private static int GetInt(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n)
            ? n
            : 0;
}
