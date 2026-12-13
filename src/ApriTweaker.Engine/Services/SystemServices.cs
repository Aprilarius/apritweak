using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text.Json;
using System.Text.RegularExpressions;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Operations;
using Microsoft.Win32;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
using Windows.Win32.UI.WindowsAndMessaging;

namespace ApriTweaker.Engine.Services;

public static class ElevationHelper
{
    public static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);
        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static bool RestartAsAdministrator()
    {
        var exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath)) return false;

        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                WorkingDirectory = Environment.CurrentDirectory,
                UseShellExecute = true,
                Verb = "runas"
            });
            return proc is not null;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            // User declined UAC prompt.
            return false;
        }
        catch
        {
            return false;
        }
    }
}

public static class ExplorerHelper
{
    public static unsafe void NotifyShellSettingsChanged()
    {
        PInvoke.SHChangeNotify(SHCNE_ID.SHCNE_ASSOCCHANGED, SHCNF_FLAGS.SHCNF_IDLIST, null, null);
        fixed (char* lParam = "Environment")
        {
            PInvoke.SendMessageTimeout(
                new HWND((nint)0xFFFF),
                0x001A, // WM_SETTINGCHANGE
                default,
                (nint)lParam,
                SEND_MESSAGE_TIMEOUT_FLAGS.SMTO_ABORTIFHUNG,
                1500,
                null);
        }
    }

    public static Task NotifyShellSettingsChangedAsync(CancellationToken ct = default) =>
        Task.Run(NotifyShellSettingsChanged, ct);

    public static async Task RestartExplorerAsync(CancellationToken ct = default)
    {
        await StopProcessesAsync(["explorer"], ct).ConfigureAwait(false);

        // Give Windows Shell a moment to auto-respawn explorer.exe before starting it manually.
        await Task.Delay(700, ct).ConfigureAwait(false);

        int sessionId;
        using (var currentProc = Process.GetCurrentProcess())
        {
            sessionId = Environment.ProcessId > 0 ? currentProc.SessionId : -1;
        }
        var active = Process.GetProcessesByName("explorer");
        var isRunning = false;
        try
        {
            isRunning = active.Any(p =>
            {
                try { return sessionId < 0 || p.SessionId == sessionId; }
                catch { return false; }
            });
        }
        finally
        {
            foreach (var proc in active) proc.Dispose();
        }

        // Only launch explorer manually if not already respawned and not running elevated (to avoid launching an elevated desktop shell).
        if (!isRunning && !ElevationHelper.IsElevated())
        {
            var explorerPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            using var _ = Process.Start(new ProcessStartInfo
            {
                FileName = explorerPath,
                UseShellExecute = true
            });
        }
    }

    public static Task<int> RestartHostProcessesAsync(IEnumerable<string> processNames, CancellationToken ct = default) =>
        StopProcessesAsync(processNames, ct);

    private static async Task<int> StopProcessesAsync(IEnumerable<string> processNames, CancellationToken ct)
    {
        var stoppedCount = 0;
        int currentSessionId;
        using (var currentProc = Process.GetCurrentProcess())
        {
            currentSessionId = currentProc.SessionId;
        }

        foreach (var name in processNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var processes = Process.GetProcessesByName(name);
            try
            {
                foreach (var proc in processes)
                {
                    try
                    {
                        if (proc.SessionId != currentSessionId) continue;
                        proc.Kill(entireProcessTree: false);
                        await proc.WaitForExitAsync(ct).ConfigureAwait(false);
                        stoppedCount++;
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch
                    {
                        // Ignore protected or already exited instances.
                    }
                }
            }
            finally
            {
                foreach (var proc in processes)
                {
                    proc.Dispose();
                }
            }
        }

        return stoppedCount;
    }
}

public sealed class RestorePointService : IRestorePointService
{
    private readonly ICommandRunner _runner;
    private readonly IAuditLogger _audit;

    public RestorePointService(ICommandRunner runner, IAuditLogger audit)
    {
        _runner = runner;
        _audit = audit;
    }

    public async Task<(bool Success, string Message)> CreateRestorePointAsync(string description, CancellationToken ct = default)
    {
        var safeDesc = PowerShellHelper.EscapeSingleQuoted(description);
        var script = $$"""
            Enable-ComputerRestore -Drive "$env:SystemDrive\" -ErrorAction SilentlyContinue
            Set-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore' -Name 'SystemRestorePointCreationFrequency' -Value 0 -Type DWord -Force -ErrorAction SilentlyContinue
            Checkpoint-Computer -Description '{{safeDesc}}' -RestorePointType 'MODIFY_SETTINGS' -ErrorAction Stop
            """;

        var (exitCode, _, stderr) = await _runner.RunAsync(script, usePowerShell: true, ct: ct).ConfigureAwait(false);
        var success = exitCode == 0;
        var msg = success ? $"Точка восстановления '{description}' создана." : $"Не удалось создать точку восстановления: {stderr}";

        await _audit.LogAsync(new AuditLogEntry
        {
            TweakId = "system-restore-point",
            TweakTitle = "Точка восстановления системы",
            Action = AuditAction.RestorePoint,
            PreviousState = TweakState.Unknown,
            ResultState = success ? TweakState.Applied : TweakState.Error,
            Success = success,
            Message = msg
        }, ct).ConfigureAwait(false);

        return (success, msg);
    }
}

public sealed class SystemDiagnosticsService : ISystemDiagnosticsService
{
    private readonly IRegistryAccessor _registry;

    public SystemDiagnosticsService(IRegistryAccessor registry)
    {
        _registry = registry;
    }

    public Task<SystemSnapshot> GetSnapshotAsync(CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var productName = _registry.ReadValue(
                RegistryHiveKind.LocalMachine, RegistryBitness.Registry64,
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "ProductName").Value?.ToString() ?? "Windows";
            var displayVersion = _registry.ReadValue(
                RegistryHiveKind.LocalMachine, RegistryBitness.Registry64,
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "DisplayVersion").Value?.ToString() ?? string.Empty;
            var build = Environment.OSVersion.Version.Build;
            if (build >= 22000 && productName.Contains("Windows 10", StringComparison.OrdinalIgnoreCase))
            {
                productName = productName.Replace("Windows 10", "Windows 11", StringComparison.OrdinalIgnoreCase);
            }

            var cpuName = _registry.ReadValue(
                RegistryHiveKind.LocalMachine, RegistryBitness.Registry64,
                @"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString").Value?.ToString()?.Trim() ?? "Unknown CPU";

            ct.ThrowIfCancellationRequested();
            var gpuName = QueryWmiFirst("SELECT Name FROM Win32_VideoController", "Name") ?? "Unknown GPU";
            ct.ThrowIfCancellationRequested();
            var (totalRamGb, availRamGb) = QueryMemoryGb();
            ct.ThrowIfCancellationRequested();

            var sysDrive = DriveInfo.GetDrives().FirstOrDefault(d => d.IsReady && d.Name.StartsWith(Path.GetPathRoot(Environment.SystemDirectory) ?? "C:", StringComparison.OrdinalIgnoreCase));
            var driveSummary = sysDrive is not null
                ? $"{sysDrive.Name.TrimEnd('\\')} — {sysDrive.AvailableFreeSpace / (1024d * 1024 * 1024):F1} ГБ / {sysDrive.TotalSize / (1024d * 1024 * 1024):F0} ГБ"
                : "N/A";

            var ramUsagePercent = totalRamGb > 0
                ? Math.Clamp(Math.Round((totalRamGb - availRamGb) / totalRamGb * 100.0, 1), 0, 100)
                : 0;
            var driveUsagePercent = sysDrive is not null && sysDrive.TotalSize > 0
                ? Math.Clamp(Math.Round((sysDrive.TotalSize - sysDrive.AvailableFreeSpace) / (double)sysDrive.TotalSize * 100.0, 1), 0, 100)
                : 0;

            return new SystemSnapshot
            {
                OsName = productName,
                OsVersion = displayVersion,
                BuildNumber = build,
                CpuName = cpuName,
                CpuCores = Environment.ProcessorCount,
                TotalRamGb = totalRamGb,
                AvailableRamGb = availRamGb,
                RamUsagePercent = ramUsagePercent,
                GpuName = gpuName,
                SystemDriveSummary = driveSummary,
                SystemDriveUsagePercent = driveUsagePercent,
                Uptime = TimeSpan.FromMilliseconds(Environment.TickCount64),
                IsElevated = ElevationHelper.IsElevated(),
                SystemRestoreAvailable = IsSystemRestoreAvailable()
            };
        }, ct);
    }

    private bool IsSystemRestoreAvailable()
    {
        var session = _registry.ReadValue(
            RegistryHiveKind.LocalMachine,
            RegistryBitness.Registry64,
            @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore",
            "RPSessionInterval");
        var restoreDisabledPolicy = _registry.ReadValue(
            RegistryHiveKind.LocalMachine,
            RegistryBitness.Registry64,
            @"SOFTWARE\Policies\Microsoft\Windows NT\SystemRestore",
            "DisableSR");
        var vssStart = _registry.ReadValue(
            RegistryHiveKind.LocalMachine,
            RegistryBitness.Registry64,
            @"SYSTEM\CurrentControlSet\Services\VSS",
            "Start");

        if (restoreDisabledPolicy.Exists
            && PowerShellHelper.TryParseInt32(restoreDisabledPolicy.Value, out var disableSr)
            && disableSr == 1)
        {
            return false;
        }
        if (vssStart.Exists
            && PowerShellHelper.TryParseInt32(vssStart.Value, out var vssVal)
            && vssVal == 4)
        {
            return false;
        }
        return !session.Exists
            || !PowerShellHelper.TryParseInt32(session.Value, out var sessionVal)
            || sessionVal != 0;
    }

    private static string? QueryWmiFirst(string query, string property)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(query);
            using var results = searcher.Get();
            foreach (var obj in results)
            {
                using (obj)
                {
                    var val = obj[property]?.ToString();
                    if (!string.IsNullOrWhiteSpace(val)) return val.Trim();
                }
            }
        }
        catch
        {
            // Ignore WMI query errors on restricted systems.
        }
        return null;
    }

    private static (double TotalGb, double AvailableGb) QueryMemoryGb()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize, FreePhysicalMemory FROM Win32_OperatingSystem");
            using var results = searcher.Get();
            foreach (var obj in results)
            {
                using (obj)
                {
                    var totalKb = Convert.ToDouble(obj["TotalVisibleMemorySize"], CultureInfo.InvariantCulture);
                    var freeKb = Convert.ToDouble(obj["FreePhysicalMemory"], CultureInfo.InvariantCulture);
                    return (Math.Round(totalKb / (1024 * 1024), 1), Math.Round(freeKb / (1024 * 1024), 1));
                }
            }
        }
        catch
        {
            // Fallback
        }
        return (0, 0);
    }
}

public sealed partial class ToolboxServices
{
    private const string OneDrivePolicyPath = @"HKLM:\SOFTWARE\Policies\Microsoft\Windows\OneDrive";
    private const string OneDriveNavClsidPath = @"HKCU:\Software\Classes\CLSID\{018D5C66-4533-4307-9B53-224DE2ED1FE6}";
    private const string EdgePolicyPath = @"HKLM:\SOFTWARE\Policies\Microsoft\Edge";
    private static readonly string[] EdgeServices = ["edgeupdate", "edgeupdatem", "MicrosoftEdgeElevationService"];

    private readonly ICommandRunner _runner;

    public ToolboxServices(ICommandRunner runner)
    {
        _runner = runner;
    }

    private static string PickDiagnostic(int code, string stdout, string stderr, string fallbackPrefix)
    {
        if (!string.IsNullOrWhiteSpace(stderr)) return stderr;
        if (!string.IsNullOrWhiteSpace(stdout)) return stdout;
        return $"{fallbackPrefix} (код {code}).";
    }

    private static JsonDocument? TryParseJsonPayload(string rawOutput)
    {
        if (string.IsNullOrWhiteSpace(rawOutput)) return null;

        var pos = 0;
        while (pos < rawOutput.Length)
        {
            var lineEnd = rawOutput.IndexOfAny(['\r', '\n'], pos);
            if (lineEnd < 0) lineEnd = rawOutput.Length;

            var line = rawOutput.AsSpan(pos, lineEnd - pos);
            var trimmed = line.TrimStart();
            if (trimmed.Length > 0 && (trimmed[0] == '[' || trimmed[0] == '{'))
            {
                try
                {
                    return JsonDocument.Parse(rawOutput.AsMemory(pos + (line.Length - trimmed.Length), trimmed.Length));
                }
                catch
                {
                    // Try the remainder of rawOutput if JSON spans multiple lines.
                    var candidateStart = pos + (line.Length - trimmed.Length);
                    try
                    {
                        return JsonDocument.Parse(rawOutput.AsMemory(candidateStart));
                    }
                    catch
                    {
                        // Ignore non-JSON log lines like "[INFO] ..." and keep scanning.
                    }
                }
            }

            pos = lineEnd + 1;
            if (pos < rawOutput.Length && lineEnd < rawOutput.Length && rawOutput[lineEnd] == '\r' && rawOutput[pos] == '\n')
            {
                pos++;
            }
        }
        return null;
    }

    private static IEnumerable<JsonElement> EnumerateObjects(JsonDocument doc) =>
        doc.RootElement.ValueKind == JsonValueKind.Array
            ? doc.RootElement.EnumerateArray()
            : [doc.RootElement];

    public async Task<IReadOnlyList<AppXPackageInfo>> GetInstalledAppXAsync(CancellationToken ct = default)
    {
        var script = """
            Get-AppxPackage | Select-Object Name, PackageFullName, Publisher, Version | ConvertTo-Json -Compress
            """;
        var (code, stdout, _) = await _runner.RunAsync(script, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];

        try
        {
            var criticalPrefixes = new[]
            {
                "Microsoft.WindowsStore", "Microsoft.WindowsTerminal", "Microsoft.DesktopAppInstaller",
                "Microsoft.UI.Xaml", "Microsoft.VCLibs", "Microsoft.NET", "Microsoft.Services.Store",
                "Microsoft.SecHealthUI", "MicrosoftWindows.Client", "Microsoft.Windows.ShellExperienceHost",
                "Microsoft.Windows.StartMenuExperienceHost", "Microsoft.AAD.BrokerPlugin"
            };

            using var doc = TryParseJsonPayload(stdout);
            if (doc is null) return [];
            var list = new List<AppXPackageInfo>();

            foreach (var el in EnumerateObjects(doc))
            {
                var name = el.TryGetProperty("Name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                var full = el.TryGetProperty("PackageFullName", out var pf) ? pf.GetString() ?? string.Empty : string.Empty;
                var pub = el.TryGetProperty("Publisher", out var p) ? p.GetString() ?? string.Empty : string.Empty;
                var ver = el.TryGetProperty("Version", out var v) ? v.GetString() ?? string.Empty : string.Empty;
                if (string.IsNullOrWhiteSpace(name)) continue;

                var isCritical = criticalPrefixes.Any(pref => name.StartsWith(pref, StringComparison.OrdinalIgnoreCase))
                    || name.Contains("Framework", StringComparison.OrdinalIgnoreCase);

                var category = name.Contains("Xbox", StringComparison.OrdinalIgnoreCase) || name.Contains("Gaming", StringComparison.OrdinalIgnoreCase)
                    ? "Игры / Xbox"
                    : name.Contains("Bing", StringComparison.OrdinalIgnoreCase) || name.Contains("Copilot", StringComparison.OrdinalIgnoreCase) || name.Contains("Clipchamp", StringComparison.OrdinalIgnoreCase)
                    ? "Bloat / AI / Реклама"
                    : isCritical ? "Системный компонент" : "Приложение";

                list.Add(new AppXPackageInfo(name, full, pub, ver, isCritical, category));
            }

            return list.OrderBy(a => a.IsCritical).ThenBy(a => a.Name).ToList();
        }
        catch
        {
            return [];
        }
    }

    public async Task<(bool Success, string Message)> RemoveAppXAsync(string packageFullName, CancellationToken ct = default)
    {
        var safe = PowerShellHelper.EscapeSingleQuoted(packageFullName);
        var script = $"Remove-AppxPackage -Package '{safe}' -ErrorAction Stop";
        var (code, stdout, stderr) = await _runner.RunAsync(script, usePowerShell: true, ct: ct).ConfigureAwait(false);
        return code == 0
            ? (true, $"Пакет {packageFullName} удалён.")
            : (false, PickDiagnostic(code, stdout, stderr, "Не удалось удалить пакет AppX"));
    }

    public async Task<IReadOnlyList<NetworkAdapterDnsInfo>> GetAdaptersDnsAsync(CancellationToken ct = default)
    {
        var script = """
            Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | ForEach-Object {
                $iface = $_
                $dns = (Get-DnsClientServerAddress -InterfaceIndex $iface.ifIndex -AddressFamily IPv4 -ErrorAction SilentlyContinue).ServerAddresses
                $regKey = "HKLM:\SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\$($iface.InterfaceGuid)"
                $ns = (Get-ItemProperty -LiteralPath $regKey -Name 'NameServer' -ErrorAction SilentlyContinue).NameServer
                $isDhcp = [string]::IsNullOrWhiteSpace($ns)
                [PSCustomObject]@{
                    Alias = $iface.Name
                    Description = $iface.InterfaceDescription
                    Servers = @($dns)
                    IsDhcp = $isDhcp
                }
            } | ConvertTo-Json -Compress
            """;
        var (code, stdout, _) = await _runner.RunAsync(script, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];

        try
        {
            using var doc = TryParseJsonPayload(stdout);
            if (doc is null) return [];
            var list = new List<NetworkAdapterDnsInfo>();

            foreach (var el in EnumerateObjects(doc))
            {
                var alias = el.TryGetProperty("Alias", out var a) ? a.GetString() ?? string.Empty : string.Empty;
                var desc = el.TryGetProperty("Description", out var d) ? d.GetString() ?? string.Empty : string.Empty;
                if (string.IsNullOrWhiteSpace(alias)) continue;
                var servers = el.TryGetProperty("Servers", out var srv) && srv.ValueKind == JsonValueKind.Array
                    ? srv.EnumerateArray().Select(s => s.GetString() ?? string.Empty).Where(s => s.Length > 0).ToList()
                    : [];
                var isDhcp = el.TryGetProperty("IsDhcp", out var dhcpProp) && dhcpProp.ValueKind is JsonValueKind.True or JsonValueKind.False
                    ? dhcpProp.GetBoolean()
                    : servers.Count == 0;
                list.Add(new NetworkAdapterDnsInfo(alias, desc, servers, isDhcp));
            }
            return list;
        }
        catch
        {
            return [];
        }
    }

    public async Task<IReadOnlyList<DnsBenchmarkResult>> BenchmarkDnsAsync(
        IEnumerable<DnsProviderInfo> providers,
        CancellationToken ct = default)
    {
        var tasks = providers.Select(async p =>
        {
            try
            {
                using var ping = new Ping();
                var times = new List<long>();
                for (var i = 0; i < 2; i++)
                {
                    ct.ThrowIfCancellationRequested();
                    var reply = await ping.SendPingAsync(p.PrimaryIpv4, TimeSpan.FromMilliseconds(1500), cancellationToken: ct).ConfigureAwait(false);
                    if (reply.Status == IPStatus.Success)
                    {
                        times.Add(reply.RoundtripTime);
                    }
                }
                return times.Count > 0
                    ? new DnsBenchmarkResult(p, (long)times.Average(), true)
                    : new DnsBenchmarkResult(p, null, false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                return new DnsBenchmarkResult(p, null, false);
            }
        });

        return (await Task.WhenAll(tasks).ConfigureAwait(false))
            .OrderBy(r => r.LatencyMs ?? long.MaxValue)
            .ToList();
    }

    public async Task<(bool Success, string Message)> SetAdapterDnsAsync(
        string interfaceAlias,
        DnsProviderInfo? provider,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(interfaceAlias))
        {
            return (false, "Не выбран сетевой адаптер.");
        }

        var safeAlias = PowerShellHelper.EscapeSingleQuoted(interfaceAlias.Trim());
        string script;
        if (provider is null)
        {
            script = $"Set-DnsClientServerAddress -InterfaceAlias '{safeAlias}' -ResetServerAddresses -ErrorAction Stop";
        }
        else
        {
            var rawIps = new[] { provider.PrimaryIpv4, provider.SecondaryIpv4, provider.PrimaryIpv6, provider.SecondaryIpv6 }
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .ToList();

            var validIps = new List<string>();
            foreach (var rawIp in rawIps)
            {
                if (!IPAddress.TryParse(rawIp, out _))
                {
                    return (false, $"Некорректный IP-адрес DNS: '{rawIp}'.");
                }
                validIps.Add($"'{PowerShellHelper.EscapeSingleQuoted(rawIp)}'");
            }

            if (validIps.Count == 0)
            {
                return (false, "Не указан ни один корректный IP-адрес DNS.");
            }
            script = $"Set-DnsClientServerAddress -InterfaceAlias '{safeAlias}' -ServerAddresses ({string.Join(",", validIps)}) -ErrorAction Stop";
        }

        var (code, stdout, stderr) = await _runner.RunAsync(script, usePowerShell: true, ct: ct).ConfigureAwait(false);
        return code == 0
            ? (true, provider is null ? $"DNS для '{interfaceAlias}' сброшен на DHCP." : $"DNS '{provider.Name}' применён к '{interfaceAlias}'.")
            : (false, PickDiagnostic(code, stdout, stderr, "Не удалось изменить DNS адаптера"));
    }

    public async Task<IReadOnlyList<WindowsFeatureInfo>> QueryOptionalFeaturesAsync(
        IReadOnlyList<WindowsFeatureInfo> catalogFeatures,
        CancellationToken ct = default)
    {
        if (catalogFeatures.Count == 0) return catalogFeatures;

        var names = string.Join(",", catalogFeatures.Select(f => $"'{PowerShellHelper.EscapeSingleQuoted(f.FeatureName)}'"));
        var script = $"Get-WindowsOptionalFeature -Online -ErrorAction Stop | Where-Object {{ $_.FeatureName -in @({names}) }} | Select-Object FeatureName, State | ConvertTo-Json -Compress";
        var (code, stdout, _) = await _runner.RunAsync(script, usePowerShell: true, ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return catalogFeatures;

        try
        {
            using var doc = TryParseJsonPayload(stdout);
            if (doc is null) return catalogFeatures;
            var stateMap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            foreach (var el in EnumerateObjects(doc))
            {
                var fname = el.TryGetProperty("FeatureName", out var fn) ? fn.GetString() : null;
                var stateVal = el.TryGetProperty("State", out var st) ? st.ToString() : string.Empty;
                if (!string.IsNullOrWhiteSpace(fname))
                {
                    stateMap[fname] = stateVal == "2" || string.Equals(stateVal, "Enabled", StringComparison.OrdinalIgnoreCase);
                }
            }

            return catalogFeatures.Select(f =>
                stateMap.TryGetValue(f.FeatureName, out var enabled) ? f with { IsEnabled = enabled } : f).ToList();
        }
        catch
        {
            return catalogFeatures;
        }
    }

    public async Task<(bool Success, string Message)> SetOptionalFeatureAsync(
        string featureName,
        bool enable,
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        var safe = PowerShellHelper.EscapeSingleQuoted(featureName);
        var script = enable
            ? $"Enable-WindowsOptionalFeature -Online -FeatureName '{safe}' -All -NoRestart -ErrorAction Stop"
            : $"Disable-WindowsOptionalFeature -Online -FeatureName '{safe}' -NoRestart -ErrorAction Stop";

        var (code, stdout, stderr) = await _runner.RunAsync(script, usePowerShell: true, onOutput: onOutput, ct: ct).ConfigureAwait(false);
        return code == 0
            ? (true, $"Компонент {featureName} {(enable ? "включён" : "отключён")} (может потребоваться перезагрузка).")
            : (false, PickDiagnostic(code, stdout, stderr, $"Ошибка управления компонентом {featureName}"));
    }

    public Task<(int ExitCode, string StdOut, string StdErr)> RunRepairCommandAsync(
        string command,
        bool usePowerShell,
        Action<CommandOutputLine>? onOutput,
        CancellationToken ct = default)
        => _runner.RunAsync(command, usePowerShell, onOutput, ct);

    public Task<IReadOnlyList<StartupEntryInfo>> GetStartupEntriesAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<StartupEntryInfo>>(() =>
        {
            var result = new List<StartupEntryInfo>();
            ReadStartupHive(Microsoft.Win32.RegistryHive.CurrentUser, RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, "Пользователь (HKCU)", result, ct);
            ReadStartupHive(Microsoft.Win32.RegistryHive.LocalMachine, RegistryHiveKind.LocalMachine, RegistryBitness.Registry64, "Система (HKLM x64)", result, ct);
            ReadStartupHive(Microsoft.Win32.RegistryHive.LocalMachine, RegistryHiveKind.LocalMachine, RegistryBitness.Registry32, "Система (HKLM x86)", result, ct);
            return result.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }, ct);
    }

    public Task<(bool Success, string Message)> SetStartupEntryEnabledAsync(
        StartupEntryInfo entry,
        bool enabled,
        CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            try
            {
                var hive = entry.Hive == RegistryHiveKind.CurrentUser
                    ? Microsoft.Win32.RegistryHive.CurrentUser
                    : Microsoft.Win32.RegistryHive.LocalMachine;
                var approvedSubKey = entry.Hive == RegistryHiveKind.LocalMachine && entry.View == RegistryBitness.Registry32
                    ? @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32"
                    : @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
                using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
                using var approvedKey = baseKey.CreateSubKey(approvedSubKey, writable: true);
                if (approvedKey is null)
                {
                    return (false, $"Не удалось открыть ключ StartupApproved для «{entry.Name}».");
                }

                var data = new byte[12];
                data[0] = enabled ? (byte)0x02 : (byte)0x03;
                if (!enabled)
                {
                    BitConverter.TryWriteBytes(data.AsSpan(4, 8), DateTime.UtcNow.ToFileTimeUtc());
                }
                approvedKey.SetValue(entry.Name, data, RegistryValueKind.Binary);
                return (true, $"Автозагрузка «{entry.Name}» {(enabled ? "включена" : "отключена")}.");
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }, ct);
    }

    private static void ReadStartupHive(
        Microsoft.Win32.RegistryHive winHive,
        RegistryHiveKind hiveKind,
        RegistryBitness bitness,
        string scopeLabel,
        List<StartupEntryInfo> output,
        CancellationToken ct)
    {
        try
        {
            ct.ThrowIfCancellationRequested();
            var runView = bitness == RegistryBitness.Registry32 ? RegistryView.Registry32 : RegistryView.Registry64;
            using var runBaseKey = RegistryKey.OpenBaseKey(winHive, runView);
            using var runKey = runBaseKey.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: false);
            if (runKey is null) return;

            var approvedSubKey = hiveKind == RegistryHiveKind.LocalMachine && bitness == RegistryBitness.Registry32
                ? @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32"
                : @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
            using var approvedBaseKey = RegistryKey.OpenBaseKey(winHive, RegistryView.Registry64);
            using var approvedKey = approvedBaseKey.OpenSubKey(approvedSubKey, writable: false);

            foreach (var name in runKey.GetValueNames())
            {
                ct.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(name)) continue;
                var cmd = runKey.GetValue(name)?.ToString() ?? string.Empty;
                var isEnabled = true;
                if (approvedKey?.GetValue(name) is byte[] bytes && bytes.Length > 0)
                {
                    isEnabled = bytes[0] % 2 == 0;
                }
                output.Add(new StartupEntryInfo(name, cmd, scopeLabel, hiveKind, isEnabled, bitness));
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Ignore inaccessible keys
        }
    }

    public Task<IReadOnlyList<WindowsServiceItemInfo>> GetWindowsServicesAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<WindowsServiceItemInfo>>(() =>
        {
            var result = new List<WindowsServiceItemInfo>();
            using var baseKey = RegistryKey.OpenBaseKey(Microsoft.Win32.RegistryHive.LocalMachine, RegistryView.Registry64);
            using var servicesRoot = baseKey.OpenSubKey(@"SYSTEM\CurrentControlSet\Services", writable: false);

            var services = ServiceController.GetServices();
            try
            {
                foreach (var svc in services)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        var isRunning = svc.Status == ServiceControllerStatus.Running;
                        var statusLabel = svc.Status switch
                        {
                            ServiceControllerStatus.Running => "Работает",
                            ServiceControllerStatus.Stopped => "Остановлена",
                            ServiceControllerStatus.Paused => "Пауза",
                            _ => svc.Status.ToString()
                        };

                        var startMode = ServiceStartModeValue.Manual;
                        if (servicesRoot is not null)
                        {
                            using var sub = servicesRoot.OpenSubKey(svc.ServiceName, writable: false);
                            if (sub?.GetValue("Start") is int startCode)
                            {
                                startMode = startCode switch
                                {
                                    2 => ServiceStartModeValue.Automatic,
                                    4 => ServiceStartModeValue.Disabled,
                                    _ => ServiceStartModeValue.Manual
                                };
                            }
                        }

                        result.Add(new WindowsServiceItemInfo(svc.ServiceName, svc.DisplayName, statusLabel, isRunning, startMode));
                    }
                    catch
                    {
                        // Skip inaccessible service entries
                    }
                }
            }
            finally
            {
                foreach (var svc in services)
                {
                    svc.Dispose();
                }
            }

            return result.OrderBy(s => s.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
        }, ct);
    }

    public async Task<(bool Success, string Message)> SetWindowsServiceModeAsync(
        string serviceName,
        ServiceStartModeValue mode,
        CancellationToken ct = default)
    {
        string safeName;
        try
        {
            safeName = ServiceScHelper.ValidateServiceName(serviceName);
        }
        catch (ArgumentException ex)
        {
            return (false, ex.Message);
        }

        if (SecurityGuard.IsBlockedServiceName(safeName))
        {
            return (false, "Операция заблокирована: изменение защищённой службы безопасности Windows запрещено.");
        }

        var arg = ServiceScHelper.ToScModeArg(mode);
        var (code, stdout, stderr) = await _runner.RunExecutableAsync(
            "sc.exe",
            ["config", safeName, "start=", arg],
            ct: ct).ConfigureAwait(false);

        return code == 0
            ? (true, $"Режим запуска службы '{safeName}' изменён на {mode}.")
            : (false, PickDiagnostic(code, stdout, stderr, $"Ошибка sc config для '{safeName}'"));
    }

    public async Task<(bool Success, string Message)> ToggleWindowsServiceStateAsync(
        string serviceName,
        bool start,
        CancellationToken ct = default)
    {
        string safeName;
        try
        {
            safeName = ServiceScHelper.ValidateServiceName(serviceName);
        }
        catch (ArgumentException ex)
        {
            return (false, ex.Message);
        }

        if (SecurityGuard.IsBlockedServiceName(safeName))
        {
            return (false, "Операция заблокирована: изменение защищённой службы безопасности Windows запрещено.");
        }

        return await Task.Run(async () =>
        {
            try
            {
                ct.ThrowIfCancellationRequested();
                using var svc = new ServiceController(safeName);
                ServiceControllerStatus? targetStatus = null;
                if (start && svc.Status != ServiceControllerStatus.Running)
                {
                    svc.Start();
                    targetStatus = ServiceControllerStatus.Running;
                }
                else if (!start && svc.Status == ServiceControllerStatus.Running)
                {
                    svc.Stop();
                    targetStatus = ServiceControllerStatus.Stopped;
                }

                if (targetStatus is null)
                {
                    return (true, $"Служба '{safeName}' уже в нужном состоянии.");
                }

                var deadline = Environment.TickCount64 + 8000;
                while (Environment.TickCount64 < deadline)
                {
                    ct.ThrowIfCancellationRequested();
                    svc.Refresh();
                    if (svc.Status == targetStatus.Value)
                    {
                        break;
                    }
                    await Task.Delay(150, ct).ConfigureAwait(false);
                }

                svc.Refresh();
                if (svc.Status != targetStatus.Value)
                {
                    return (false, $"Служба '{safeName}' не перешла в состояние {targetStatus.Value} (текущее: {svc.Status}).");
                }

                return start
                    ? (true, $"Служба '{safeName}' запущена.")
                    : (true, $"Служба '{safeName}' остановлена.");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
        }, ct).ConfigureAwait(false);
    }

    [GeneratedRegex(@"([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})\s+\((.+)\)\s*(\*?)\s*$")]
    private static partial Regex PowerPlanLineRegex();

    public async Task<IReadOnlyList<PowerPlanInfo>> GetPowerPlansAsync(CancellationToken ct = default)
    {
        var (code, stdout, _) = await _runner.RunExecutableAsync("powercfg.exe", ["/list"], ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];

        var result = new List<PowerPlanInfo>();
        var regex = PowerPlanLineRegex();

        foreach (var line in stdout.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var match = regex.Match(line.TrimEnd());
            if (!match.Success) continue;
            var guid = match.Groups[1].Value;
            var name = match.Groups[2].Value.Trim();
            var isActive = match.Groups[3].Value.Contains('*');
            result.Add(new PowerPlanInfo(guid, name, isActive));
        }

        return result;
    }

    public async Task<(bool Success, string Message)> SetActivePowerPlanAsync(string guid, CancellationToken ct = default)
    {
        if (!Guid.TryParse(guid, out var parsed))
        {
            return (false, "Некорректный GUID схемы электропитания.");
        }

        var (code, stdout, stderr) = await _runner.RunExecutableAsync(
            "powercfg.exe",
            ["/setactive", parsed.ToString("D")],
            ct: ct).ConfigureAwait(false);

        return code == 0
            ? (true, "Активная схема электропитания переключена.")
            : (false, PickDiagnostic(code, stdout, stderr, "Ошибка powercfg"));
    }

    public Task<IReadOnlyList<InstalledWin32AppInfo>> GetInstalledWin32AppsAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<InstalledWin32AppInfo>>(() =>
        {
            var list = new List<InstalledWin32AppInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            ReadUninstallHive(Microsoft.Win32.RegistryHive.LocalMachine, RegistryView.Registry64, "Система (x64)", list, seen, ct);
            ReadUninstallHive(Microsoft.Win32.RegistryHive.LocalMachine, RegistryView.Registry32, "Система (x86)", list, seen, ct);
            ReadUninstallHive(Microsoft.Win32.RegistryHive.CurrentUser, RegistryView.Registry64, "Пользователь", list, seen, ct);

            return list.OrderBy(a => a.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
        }, ct);
    }

    public (bool Success, string Message) LaunchWin32Uninstaller(InstalledWin32AppInfo app)
    {
        try
        {
            var rawCmd = Environment.ExpandEnvironmentVariables(app.UninstallCommand.Trim());
            if (string.IsNullOrWhiteSpace(rawCmd))
            {
                return (false, "Команда удаления пуста.");
            }

            if (!TrySplitUninstallCommand(rawCmd, out var fileName, out var arguments))
            {
                return (false, "Некорректная строка запуска деинсталлятора.");
            }

            if (IsMsiExecFileName(fileName) && TryRewriteMsiInstallFlagToUninstall(arguments, out var uninstallArgs))
            {
                arguments = uninstallArgs;
            }

            if (Path.IsPathRooted(fileName) && !File.Exists(fileName))
            {
                return (false, $"Файл деинсталлятора не найден: «{fileName}».");
            }

            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = true
            });
            return proc is not null
                ? (true, $"Запущено удаление «{app.DisplayName}».")
                : (false, "Не удалось запустить процесс деинсталляции.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return (false, "Запуск деинсталлятора отменён пользователем.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    public static bool TrySplitUninstallCommand(string rawCommand, out string fileName, out string arguments)
    {
        fileName = string.Empty;
        arguments = string.Empty;
        var trimmed = rawCommand.Trim();
        if (string.IsNullOrEmpty(trimmed)) return false;

        if (trimmed.StartsWith('"'))
        {
            var endQuote = trimmed.IndexOf('"', 1);
            if (endQuote <= 1) return false;
            fileName = trimmed[1..endQuote].Trim();
            arguments = trimmed[(endQuote + 1)..].Trim();
            return !string.IsNullOrWhiteSpace(fileName);
        }

        if (File.Exists(trimmed))
        {
            fileName = trimmed;
            return true;
        }

        ReadOnlySpan<string> knownExts = [".exe", ".msi", ".bat", ".cmd", ".com", ".vbs", ".ps1", ".msc"];
        foreach (var ext in knownExts)
        {
            var searchPos = 0;
            while (searchPos < trimmed.Length)
            {
                var extIdx = trimmed.IndexOf(ext, searchPos, StringComparison.OrdinalIgnoreCase);
                if (extIdx < 0) break;

                var endOfExt = extIdx + ext.Length;
                if (endOfExt == trimmed.Length
                    || char.IsWhiteSpace(trimmed[endOfExt])
                    || trimmed[endOfExt] == '/')
                {
                    fileName = trimmed[..endOfExt].Trim();
                    arguments = trimmed[endOfExt..].Trim();
                    return !string.IsNullOrWhiteSpace(fileName);
                }

                searchPos = endOfExt;
            }
        }

        var firstSpace = trimmed.IndexOf(' ');
        if (firstSpace > 0)
        {
            fileName = trimmed[..firstSpace].Trim();
            arguments = trimmed[(firstSpace + 1)..].Trim();
        }
        else
        {
            fileName = trimmed;
        }
        return !string.IsNullOrWhiteSpace(fileName);
    }

    private static bool IsMsiExecFileName(string fileName)
    {
        var name = Path.GetFileName(fileName.Trim());
        return name.Equals("msiexec.exe", StringComparison.OrdinalIgnoreCase)
            || name.Equals("msiexec", StringComparison.OrdinalIgnoreCase);
    }

    [GeneratedRegex(@"(^|\s)[/-][Ii](?=\s*\{?[0-9A-Fa-f]{8}-)")]
    private static partial Regex MsiInstallFlagRegex();

    public static bool TryRewriteMsiInstallFlagToUninstall(string arguments, out string rewritten)
    {
        var match = MsiInstallFlagRegex().Match(arguments);
        if (!match.Success)
        {
            rewritten = arguments;
            return false;
        }

        var prefixLen = match.Groups[1].Length;
        var flagIdx = match.Index + prefixLen;
        rewritten = string.Concat(arguments.AsSpan(0, flagIdx), "/X", arguments.AsSpan(flagIdx + 2));
        return true;
    }

    public static bool IsValidWingetId(string? packageId)
    {
        if (string.IsNullOrWhiteSpace(packageId)) return false;
        var trimmed = packageId.Trim();
        foreach (var ch in trimmed)
        {
            if (char.IsControl(ch) || char.IsWhiteSpace(ch) || ch is '"' or '\'' or '&' or '|' or '>' or '<' or ';' or '%' or '^' or '(' or ')' or '$')
            {
                return false;
            }
        }
        return true;
    }

    public Task<(int ExitCode, string StdOut, string StdErr)> RunWingetPackageActionAsync(
        string verb,
        string packageId,
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        if (!verb.Equals("install", StringComparison.OrdinalIgnoreCase)
            && !verb.Equals("upgrade", StringComparison.OrdinalIgnoreCase)
            && !verb.Equals("uninstall", StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult((-1, string.Empty, $"Недопустимая операция winget: '{verb}'."));
        }

        if (!IsValidWingetId(packageId))
        {
            return Task.FromResult((-1, string.Empty, $"Некорректный Winget ID: '{packageId}'."));
        }

        var args = new List<string>
        {
            verb,
            "--id",
            packageId.Trim(),
            "-e",
            "--silent",
            "--accept-source-agreements"
        };
        if (verb.Equals("install", StringComparison.OrdinalIgnoreCase))
        {
            args.Add("--accept-package-agreements");
        }
        return _runner.RunExecutableAsync("winget", args, onOutput, ct);
    }

    public Task<(int ExitCode, string StdOut, string StdErr)> ExportWingetPackagesAsync(
        string outputJsonPath,
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default) =>
        _runner.RunExecutableAsync("winget", ["export", "-o", outputJsonPath, "--accept-source-agreements"], onOutput, ct);

    public Task<(int ExitCode, string StdOut, string StdErr)> ImportWingetPackagesAsync(
        string inputJsonPath,
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default) =>
        _runner.RunExecutableAsync(
            "winget",
            ["import", "-i", inputJsonPath, "--accept-package-agreements", "--accept-source-agreements"],
            onOutput,
            ct);

    public async Task<IReadOnlyList<WingetUpgradeItem>> GetWingetUpgradesAsync(CancellationToken ct = default)
    {
        var (_, stdout, _) = await _runner.RunExecutableAsync(
            "winget",
            ["upgrade", "--include-unknown", "--accept-source-agreements"],
            ct: ct).ConfigureAwait(false);
        return ParseWingetUpgrades(stdout);
    }

    public static IReadOnlyList<WingetUpgradeItem> ParseWingetUpgrades(string? stdout)
    {
        if (string.IsNullOrWhiteSpace(stdout)) return [];

        var lines = stdout.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries);
        var sepIndex = -1;
        for (var i = 0; i < lines.Length; i++)
        {
            var trimmed = lines[i].Trim();
            if (trimmed.Length >= 20 && trimmed.All(c => c == '-'))
            {
                sepIndex = i;
                break;
            }
        }

        if (sepIndex <= 0) return [];

        var results = new List<WingetUpgradeItem>();
        for (var i = sepIndex + 1; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('-')) continue;

            // Split by 2+ spaces to reliably handle spaces inside app names across RU/EN locales
            var cols = MultiSpaceRegex().Split(line);
            if (cols.Length < 4) continue;

            var name = cols[0].Trim();
            var id = cols[1].Trim();
            var currentVer = cols[2].Trim();
            var availVer = cols[3].Trim();
            var source = cols.Length >= 5 ? cols[4].Trim() : "winget";

            if (!IsValidWingetId(id) || string.IsNullOrWhiteSpace(availVer)) continue;
            if (string.Equals(currentVer, availVer, StringComparison.OrdinalIgnoreCase)) continue;

            results.Add(new WingetUpgradeItem(id, name, currentVer, availVer, source));
        }

        return results;
    }

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex MultiSpaceRegex();

    public Task<(int ExitCode, string StdOut, string StdErr)> UpgradeAllWingetAsync(
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default) =>
        _runner.RunExecutableAsync(
            "winget",
            ["upgrade", "--all", "--silent", "--accept-package-agreements", "--accept-source-agreements"],
            onOutput,
            ct);

    public Task<(int ExitCode, string StdOut, string StdErr)> RunWinSxSCleanupAsync(
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default) =>
        _runner.RunExecutableAsync(
            "dism.exe",
            ["/Online", "/Cleanup-Image", "/StartComponentCleanup"],
            onOutput,
            ct);

    public async Task<HashSet<string>> GetInstalledWingetIdsAsync(CancellationToken ct = default)
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"apri-winget-export-{Guid.NewGuid():N}.json");
        try
        {
            var (code, _, _) = await _runner.RunExecutableAsync(
                "winget",
                ["export", "-o", tempFile, "--accept-source-agreements"],
                ct: ct).ConfigureAwait(false);
            if (code == 0 && File.Exists(tempFile))
            {
                var json = await File.ReadAllTextAsync(tempFile, ct).ConfigureAwait(false);
                var parsed = ParseWingetExportJson(json);
                if (parsed.Count > 0)
                {
                    return parsed;
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Fallback to tabular winget list below.
        }
        finally
        {
            try { if (File.Exists(tempFile)) File.Delete(tempFile); } catch { }
        }

        var (listCode, stdout, _) = await _runner.RunExecutableAsync(
            "winget",
            ["list", "--accept-source-agreements"],
            ct: ct).ConfigureAwait(false);
        if (listCode != 0 || string.IsNullOrWhiteSpace(stdout))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        return ParseWingetTabularOutput(stdout)
            .Select(r => r.Id)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyList<WingetAppInfo>> SearchWingetAsync(
        string query,
        IReadOnlySet<string>? installedIds = null,
        CancellationToken ct = default)
    {
        var safeQuery = query?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(safeQuery)) return [];

        var (code, stdout, _) = await _runner.RunExecutableAsync(
            "winget",
            ["search", "--query", safeQuery, "--count", "25", "--accept-source-agreements"],
            ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];

        return ParseWingetTabularOutput(stdout, installedIds);
    }

    public static HashSet<string> ParseWingetExportJson(string json)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(json)) return result;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("Sources", out var sources) || sources.ValueKind != JsonValueKind.Array)
            {
                return result;
            }

            foreach (var source in sources.EnumerateArray())
            {
                if (!source.TryGetProperty("Packages", out var packages) || packages.ValueKind != JsonValueKind.Array)
                {
                    continue;
                }

                foreach (var pkg in packages.EnumerateArray())
                {
                    if (pkg.TryGetProperty("PackageIdentifier", out var idProp))
                    {
                        var id = idProp.GetString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(id))
                        {
                            result.Add(id);
                        }
                    }
                }
            }
        }
        catch
        {
            // Ignore malformed winget export payloads.
        }

        return result;
    }

    public static IReadOnlyList<WingetAppInfo> ParseWingetTabularOutput(
        string output,
        IReadOnlySet<string>? installedIds = null)
    {
        var items = new List<WingetAppInfo>();
        if (string.IsNullOrWhiteSpace(output)) return items;

        var lines = output.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .ToArray();
        var sepIdx = Array.FindIndex(lines, l => l.Trim().Length >= 10 && l.Trim().All(c => c == '-'));
        if (sepIdx <= 0) return items;

        var header = lines[sepIdx - 1];
        var idStart = FindColumnIndex(header, "Id", "ИД", "Идентификатор");
        var versionStart = FindColumnIndex(header, "Version", "Версия");
        if (idStart <= 0 || versionStart <= idStart) return items;

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = sepIdx + 1; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.Length <= idStart) continue;

            var name = line[..Math.Min(idStart, line.Length)].Trim();
            var idSliceEnd = Math.Min(versionStart, line.Length);
            if (idSliceEnd <= idStart) continue;

            var rawId = line[idStart..idSliceEnd].Trim();
            var spaceInId = rawId.IndexOf(' ');
            var id = spaceInId > 0 ? rawId[..spaceInId] : rawId;
            if (string.IsNullOrWhiteSpace(id) || id.EndsWith('…') || (!id.Contains('.') && !IsStoreProductId(id))) continue;
            if (!seen.Add(id)) continue;

            var version = line.Length > versionStart
                ? line[versionStart..].Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty
                : string.Empty;

            var displayName = string.IsNullOrWhiteSpace(name) ? id : name;
            var isInstalled = installedIds is not null && installedIds.Contains(id);
            items.Add(new WingetAppInfo(
                id,
                displayName,
                "Winget",
                string.IsNullOrWhiteSpace(version) ? id : $"ID: {id} • v{version}",
                isInstalled));
        }

        return items;
    }

    private static bool IsStoreProductId(string id) =>
        id.Length is >= 10 and <= 16 && id.All(char.IsLetterOrDigit);

    private static int FindColumnIndex(string header, params string[] names)
    {
        foreach (var colName in names)
        {
            var idx = header.IndexOf(colName, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) return idx;
        }
        return -1;
    }

    public async Task<(bool Success, string Message)> UninstallOneDriveAsync(
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        var script = $$"""
            $ErrorActionPreference = 'Stop'
            Stop-Process -Name OneDrive -Force -ErrorAction SilentlyContinue
            $candidates = @(
                "$env:SystemRoot\SysWOW64\OneDriveSetup.exe",
                "$env:SystemRoot\System32\OneDriveSetup.exe"
            )
            foreach ($dir in @("$env:LocalAppData\Microsoft\OneDrive", "$env:ProgramFiles\Microsoft OneDrive", "${env:ProgramFiles(x86)}\Microsoft OneDrive")) {
                if (Test-Path $dir) {
                    $found = Get-ChildItem -Path $dir -Filter 'OneDriveSetup.exe' -Recurse -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
                    if ($found) { $candidates += $found }
                }
            }
            foreach ($setup in ($candidates | Select-Object -Unique)) {
                if (Test-Path -LiteralPath $setup) {
                    $sig = Get-AuthenticodeSignature -LiteralPath $setup
                    if ($sig.Status -ne 'Valid' -or $sig.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation') {
                        continue
                    }
                    $odProc = Start-Process $setup -ArgumentList '/uninstall' -Wait -NoNewWindow -PassThru
                    if ($null -ne $odProc -and $odProc.ExitCode -ne 0) {
                        throw "OneDriveSetup.exe failed with exit code $($odProc.ExitCode)"
                    }
                    break
                }
            }
            New-Item -Path '{{OneDrivePolicyPath}}' -Force | Out-Null
            Set-ItemProperty -Path '{{OneDrivePolicyPath}}' -Name 'DisableFileSyncNGSC' -Value 1 -Type DWord -Force
            New-Item -Path '{{OneDriveNavClsidPath}}' -Force | Out-Null
            Set-ItemProperty -Path '{{OneDriveNavClsidPath}}' -Name 'System.IsPinnedToNameSpaceTree' -Value 0 -Type DWord -Force
            Write-Output 'OneDrive uninstalled and policy blocked.'
            """;

        var (code, stdout, stderr) = await _runner.RunAsync(script, usePowerShell: true, onOutput: onOutput, ct: ct).ConfigureAwait(false);
        if (code == 0)
        {
            await ExplorerHelper.NotifyShellSettingsChangedAsync(ct).ConfigureAwait(false);
            return (true, "OneDrive полностью удалён и заблокирован.");
        }
        return (false, PickDiagnostic(code, stdout, stderr, "Ошибка удаления OneDrive"));
    }

    public async Task<(bool Success, string Message)> RestoreOneDriveAsync(
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        var script = $$"""
            $ErrorActionPreference = 'Stop'
            if (Test-Path '{{OneDrivePolicyPath}}') {
                Remove-ItemProperty -Path '{{OneDrivePolicyPath}}' -Name 'DisableFileSyncNGSC' -ErrorAction SilentlyContinue
            }
            if (Test-Path '{{OneDriveNavClsidPath}}') {
                Set-ItemProperty -Path '{{OneDriveNavClsidPath}}' -Name 'System.IsPinnedToNameSpaceTree' -Value 1 -Type DWord -Force
            }
            $setup = @("$env:SystemRoot\SysWOW64\OneDriveSetup.exe", "$env:SystemRoot\System32\OneDriveSetup.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
            if ($setup) {
                Start-Process $setup -Wait -NoNewWindow
            } else {
                winget install --id Microsoft.OneDrive -e --silent --accept-package-agreements --accept-source-agreements
                if ($LASTEXITCODE -ne 0) { throw "winget install Microsoft.OneDrive failed ($LASTEXITCODE)" }
            }
            Write-Output 'OneDrive policy restored and setup launched.'
            """;

        var (code, stdout, stderr) = await _runner.RunAsync(script, usePowerShell: true, onOutput: onOutput, ct: ct).ConfigureAwait(false);
        if (code == 0)
        {
            await ExplorerHelper.NotifyShellSettingsChangedAsync(ct).ConfigureAwait(false);
            return (true, "OneDrive разблокирован и восстановлен.");
        }
        return (false, PickDiagnostic(code, stdout, stderr, "Ошибка восстановления OneDrive"));
    }

    public async Task<(bool Success, string Message)> DisableEdgeBloatAsync(
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        var svcArray = string.Join(", ", EdgeServices.Select(s => $"'{s}'"));
        var script = $$"""
            $ErrorActionPreference = 'Stop'
            foreach ($svc in @({{svcArray}})) {
                if (Get-Service -Name $svc -ErrorAction SilentlyContinue) {
                    Stop-Service -Name $svc -Force -ErrorAction SilentlyContinue
                    sc.exe config $svc start= disabled | Out-Null
                    if ($LASTEXITCODE -ne 0) { throw "sc config $svc failed ($LASTEXITCODE)" }
                }
            }
            Get-ScheduledTask -TaskName 'MicrosoftEdgeUpdateTaskMachine*' -ErrorAction SilentlyContinue | Disable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null
            New-Item -Path '{{EdgePolicyPath}}' -Force | Out-Null
            foreach ($name in @('StartupBoostEnabled', 'BackgroundModeEnabled', 'HubsSidebarEnabled', 'EdgeShoppingAssistantEnabled')) {
                Set-ItemProperty -Path '{{EdgePolicyPath}}' -Name $name -Value 0 -Type DWord -Force
            }
            Write-Output 'Edge background bloat and EdgeUpdate tasks suppressed.'
            """;

        var (code, stdout, stderr) = await _runner.RunAsync(script, usePowerShell: true, onOutput: onOutput, ct: ct).ConfigureAwait(false);
        return code == 0
            ? (true, "Фоновые службы, EdgeUpdate и рекламные политики Edge отключены.")
            : (false, PickDiagnostic(code, stdout, stderr, "Ошибка очистки Edge"));
    }

    public async Task<(bool Success, string Message)> RestoreEdgeDefaultsAsync(
        Action<CommandOutputLine>? onOutput = null,
        CancellationToken ct = default)
    {
        var script = $$"""
            $ErrorActionPreference = 'Stop'
            $modes = @{ 'edgeupdate' = 'auto'; 'edgeupdatem' = 'demand'; 'MicrosoftEdgeElevationService' = 'demand' }
            foreach ($kv in $modes.GetEnumerator()) {
                if (Get-Service -Name $kv.Key -ErrorAction SilentlyContinue) {
                    sc.exe config $kv.Key start= $kv.Value | Out-Null
                    if ($LASTEXITCODE -ne 0) { throw "sc config $($kv.Key) failed ($LASTEXITCODE)" }
                }
            }
            Get-ScheduledTask -TaskName 'MicrosoftEdgeUpdateTaskMachine*' -ErrorAction SilentlyContinue | Enable-ScheduledTask -ErrorAction SilentlyContinue | Out-Null
            if (Test-Path '{{EdgePolicyPath}}') {
                foreach ($name in @('StartupBoostEnabled', 'BackgroundModeEnabled', 'HubsSidebarEnabled', 'EdgeShoppingAssistantEnabled')) {
                    Remove-ItemProperty -Path '{{EdgePolicyPath}}' -Name $name -ErrorAction SilentlyContinue
                }
            }
            Write-Output 'Edge update services and default policies restored.'
            """;

        var (code, stdout, stderr) = await _runner.RunAsync(script, usePowerShell: true, onOutput: onOutput, ct: ct).ConfigureAwait(false);
        return code == 0
            ? (true, "Стандартные службы и политики Microsoft Edge восстановлены.")
            : (false, PickDiagnostic(code, stdout, stderr, "Ошибка восстановления Edge"));
    }

    private static void ReadUninstallHive(
        Microsoft.Win32.RegistryHive hive,
        RegistryView view,
        string scopeLabel,
        List<InstalledWin32AppInfo> output,
        HashSet<string> seen,
        CancellationToken ct)
    {
        try
        {
            ct.ThrowIfCancellationRequested();
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var uninstallKey = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", writable: false);
            if (uninstallKey is null) return;

            foreach (var subName in uninstallKey.GetSubKeyNames())
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    using var sub = uninstallKey.OpenSubKey(subName, writable: false);
                    if (sub is null) continue;

                    if (sub.GetValue("SystemComponent") is int sc && sc == 1) continue;
                    if (sub.GetValue("ParentKeyName") is not null) continue;

                    var displayName = sub.GetValue("DisplayName")?.ToString()?.Trim();
                    var uninstallCmd = sub.GetValue("UninstallString")?.ToString()?.Trim();
                    if (string.IsNullOrWhiteSpace(displayName) || string.IsNullOrWhiteSpace(uninstallCmd)) continue;
                    if (!seen.Add($"{displayName}|{scopeLabel}")) continue;

                    var publisher = sub.GetValue("Publisher")?.ToString()?.Trim() ?? "—";
                    var version = sub.GetValue("DisplayVersion")?.ToString()?.Trim() ?? string.Empty;
                    output.Add(new InstalledWin32AppInfo(displayName, publisher, version, uninstallCmd, scopeLabel));
                }
                catch
                {
                    // Skip inaccessible uninstall entries
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Ignore root errors
        }
    }
}

public sealed class WindowsComponentRestartService : IComponentRestartService
{
    private static readonly string[] StartAndSearchHosts =
    [
        "StartMenuExperienceHost",
        "SearchHost",
        "SearchApp"
    ];

    private readonly ICommandRunner _runner;

    public WindowsComponentRestartService(ICommandRunner runner)
    {
        _runner = runner;
    }

    public async Task<IReadOnlyList<string>> RestartForTweaksAsync(IEnumerable<TweakDefinition> tweaks, CancellationToken ct = default)
    {
        var list = tweaks.DistinctBy(t => t.Id).ToList();
        if (list.Count == 0) return [];

        await ExplorerHelper.NotifyShellSettingsChangedAsync(ct).ConfigureAwait(false);

        var restarted = new List<string>();
        var needsExplorer = list.Any(t => t.RequiresExplorerRestart);
        var needsStartOrSearch = list.Any(TouchesStartOrSearchHost);
        var needsDnsFlush = list.Any(TouchesDnsOrNetworkSettings);

        if (needsExplorer)
        {
            await ExplorerHelper.RestartExplorerAsync(ct).ConfigureAwait(false);
            restarted.Add("Explorer");
        }

        if (needsStartOrSearch)
        {
            var stoppedHosts = await ExplorerHelper.RestartHostProcessesAsync(StartAndSearchHosts, ct).ConfigureAwait(false);
            if (!needsExplorer && stoppedHosts > 0)
            {
                restarted.Add("StartSearch");
            }
        }

        if (needsDnsFlush)
        {
            try
            {
                var (exitCode, _, _) = await _runner.RunExecutableAsync("ipconfig.exe", ["/flushdns"], ct: ct).ConfigureAwait(false);
                if (exitCode == 0)
                {
                    restarted.Add("DnsCache");
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Ignore transient DNS client service failures if service is intentionally disabled.
            }
        }

        return restarted;
    }

    private static bool TouchesStartOrSearchHost(TweakDefinition tweak)
    {
        if (tweak.Id.Contains("search", StringComparison.OrdinalIgnoreCase)
            || tweak.Id.Contains("copilot", StringComparison.OrdinalIgnoreCase)
            || tweak.Id.Contains("phone-link", StringComparison.OrdinalIgnoreCase)
            || tweak.Id.Contains("taskbar", StringComparison.OrdinalIgnoreCase)
            || tweak.Id.Contains("-start-", StringComparison.OrdinalIgnoreCase)
            || tweak.Id.EndsWith("-start", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        foreach (var reg in tweak.Operations.OfType<RegistryOperation>())
        {
            if (reg.SubKey.Contains("Search", StringComparison.OrdinalIgnoreCase)
                || reg.SubKey.Contains("WindowsCopilot", StringComparison.OrdinalIgnoreCase)
                || reg.SubKey.EndsWith(@"\Start", StringComparison.OrdinalIgnoreCase)
                || reg.ValueName.StartsWith("Start_", StringComparison.OrdinalIgnoreCase)
                || reg.ValueName.Contains("Taskbar", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TouchesDnsOrNetworkSettings(TweakDefinition tweak)
    {
        if (tweak.Category == TweakCategory.Network) return true;
        return tweak.Operations.OfType<RegistryOperation>().Any(r =>
            r.SubKey.Contains("Dnscache", StringComparison.OrdinalIgnoreCase)
            || r.SubKey.Contains("DNSClient", StringComparison.OrdinalIgnoreCase));
    }
}
