using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public sealed partial class ToolboxViewModel
{
    private readonly INetworkInspectorService _networkInspector;
    private readonly IFirewallRuleService _firewallRules;
    private readonly IScheduledTaskInspectorService _taskInspector;
    private readonly IDriverStoreService _driverStore;
    private readonly ICrashDiagnosticsService _crashDiagnostics;
    private readonly ISystemRepairService _systemRepair;
    private readonly IContextMenuService _contextMenu;
    private readonly IDiskAnalyzerService _diskAnalyzer;
    private readonly IBatteryHealthService _batteryHealthService;
    private readonly IMsiModeService _msiMode;

    public bool IsFullEdition => !ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild;

    // --- v4.2 US4: Context Menu Manager ---
    public BulkObservableCollection<ContextMenuEntry> ContextMenuEntries { get; } = [];

    [RelayCommand]
    public async Task LoadContextMenuEntriesAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var entries = await _contextMenu.GetEntriesAsync();
            ContextMenuEntries.ReplaceAll(entries);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Контекстное меню", "Context Menu"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ToggleContextMenuEntryAsync(ContextMenuEntry? entry)
    {
        if (entry is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var target = !entry.IsEnabled;
            var (ok, msg) = await _contextMenu.SetEntryEnabledAsync(entry, target);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var entries = await _contextMenu.GetEntriesAsync();
                ContextMenuEntries.ReplaceAll(entries);
            }
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Контекстное меню", "Context Menu"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    // --- v4.2 US4: Disk Space Analyzer ---
    private CancellationTokenSource? _diskScanCts;

    [ObservableProperty]
    private string _diskAnalyzeRoot = @"C:\";

    [ObservableProperty]
    private bool _isDiskScanning;

    public BulkObservableCollection<DiskFolderEntry> DiskFolders { get; } = [];

    [RelayCommand]
    private void CancelDiskAnalyze()
    {
        try { _diskScanCts?.Cancel(); } catch { }
    }

    [RelayCommand]
    public async Task AnalyzeDiskAsync()
    {
        if (IsBusy) return;
        var root = (DiskAnalyzeRoot ?? @"C:\").Trim();
        if (!Directory.Exists(root))
        {
            _showSnackbar(L($"Папка не найдена: {root}", $"Folder not found: {root}"), null, null);
            return;
        }

        IsBusy = true;
        IsDiskScanning = true;
        var cts = new CancellationTokenSource();
        var prev = Interlocked.Exchange(ref _diskScanCts, cts);
        try { prev?.Cancel(); prev?.Dispose(); } catch { }

        AppendConsole(L($"Сканирование размера папок в {root}...", $"Scanning folder sizes in {root}..."));
        try
        {
            var folders = await _diskAnalyzer.AnalyzeTopFoldersAsync(root, maxResults: 25, ct: cts.Token);
            DiskFolders.ReplaceAll(folders);
            AppendConsole(L($"Найдено каталогов: {folders.Count}.", $"Analyzed top {folders.Count} folders."));
        }
        catch (OperationCanceledException)
        {
            AppendConsole(L("Сканирование диска отменено.", "Disk scan cancelled."));
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Анализ диска", "Disk Analyzer"));
        }
        finally
        {
            Interlocked.CompareExchange(ref _diskScanCts, null, cts);
            cts.Dispose();
            IsDiskScanning = false;
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenFolderInExplorer(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return;
        try
        {
            using var _ = Process.Start(new ProcessStartInfo("explorer.exe", $"\"{path}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
    }

    // --- v4.2 US4: Battery Health & PCIe MSI-Mode ---
    [ObservableProperty]
    private BatteryHealthReport? _batteryHealth;

    [ObservableProperty]
    private string _batterySummaryText = string.Empty;

    public BulkObservableCollection<PciMsiDevice> PciMsiDevices { get; } = [];

    [RelayCommand]
    public async Task LoadHardwareInspectorsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var report = await _batteryHealthService.GetBatteryHealthAsync();
            BatteryHealth = report;
            UpdateBatterySummaryText();

            if (IsFullEdition)
            {
                var devices = await _msiMode.GetPciDevicesAsync();
                PciMsiDevices.ReplaceAll(devices);
            }
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Оборудование", "Hardware"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task TogglePciMsiModeAsync(PciMsiDevice? device)
    {
        if (device is null || IsBusy || !IsFullEdition) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _msiMode.SetMsiSupportedAsync(device, !device.MsiSupported);
            AppendConsole(msg);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var devices = await _msiMode.GetPciDevicesAsync();
                PciMsiDevices.ReplaceAll(devices);
            }
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, "MSI-Mode");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // --- v4.1 US3: Winget Upgrader ---
    public BulkObservableCollection<WingetUpgradeItem> WingetUpgrades { get; } = [];

    [ObservableProperty]
    private bool _hasWingetUpgrades;

    [RelayCommand]
    public async Task LoadWingetUpgradesAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        AppendConsole(L("Проверка доступных обновлений Winget...", "Checking available Winget upgrades..."));
        try
        {
            var items = await _toolbox.GetWingetUpgradesAsync();
            WingetUpgrades.ReplaceAll(items);
            HasWingetUpgrades = WingetUpgrades.Count > 0;
            var msg = HasWingetUpgrades
                ? L($"Найдено обновлений Winget: {WingetUpgrades.Count}", $"Winget upgrades available: {WingetUpgrades.Count}")
                : L("Все пакеты Winget актуальны.", "All Winget packages are up to date.");
            AppendConsole(msg);
            _showSnackbar(msg, null, null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, "Winget Upgrades");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ClearWingetUpgrades()
    {
        WingetUpgrades.Clear();
        HasWingetUpgrades = false;
    }

    [RelayCommand]
    private async Task UpgradeSingleWingetAppAsync(WingetUpgradeItem? item)
    {
        if (item is null || IsBusy) return;
        IsBusy = true;
        AppendConsole(L($"Обновление {item.Name} ({item.VersionTransition})...", $"Upgrading {item.Name} ({item.VersionTransition})..."));
        try
        {
            var (code, _, stderr) = await _toolbox.RunWingetPackageActionAsync("upgrade", item.Id, line => AppendConsole(line.Text));
            if (code == 0)
            {
                WingetUpgrades.Remove(item);
                HasWingetUpgrades = WingetUpgrades.Count > 0;
                _showSnackbar(L($"Обновлено: {item.Name}", $"Upgraded: {item.Name}"), null, null);
            }
            else
            {
                _showSnackbar(L($"Ошибка обновления {item.Name}: {stderr}", $"Upgrade failed for {item.Name}: {stderr}"), null, null);
            }
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, "Winget Upgrade");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RunUnlockPolicyLocksAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var (_, summary) = await Task.Run(() => _systemRepair.UnlockAllPolicyLocks());
            AppendConsole(summary);
            _showSnackbar(summary, null, null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Разблокировка", "Policy Unlocker"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RebuildIconCacheAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        AppendConsole(L("Пересборка кэша иконок и миниатюр Проводника...", "Rebuilding Explorer icon & thumbnail cache..."));
        try
        {
            var (_, msg) = await _systemRepair.RebuildIconAndThumbnailCacheAsync(line => AppendConsole(line.Text));
            AppendConsole(msg);
            _showSnackbar(msg, null, null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Кэш иконок", "Icon Cache"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RunWinSxSCleanupAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        AppendConsole(L("Запуск очистки WinSxS (DISM /StartComponentCleanup)...", "Running WinSxS cleanup (DISM /StartComponentCleanup)..."));
        try
        {
            var (code, _, stderr) = await _toolbox.RunWinSxSCleanupAsync(line => AppendConsole(line.Text));
            var msg = code == 0
                ? L("Очистка хранилища компонентов WinSxS завершена.", "WinSxS component store cleanup completed.")
                : L($"DISM завершился с кодом {code}: {stderr}", $"DISM exited with code {code}: {stderr}");
            AppendConsole(msg);
            _showSnackbar(msg, null, null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, "WinSxS Cleanup");
        }
        finally
        {
            IsBusy = false;
        }
    }

    // --- Console collapse/expand toggle ---
    [ObservableProperty]
    private bool _isConsoleExpanded = true;

    [RelayCommand]
    private void ToggleConsoleExpanded() => IsConsoleExpanded = !IsConsoleExpanded;

    // --- US2: Ports Inspector ---
    public List<NetworkPortEntry> AllPorts { get; } = [];
    public BulkObservableCollection<NetworkPortEntry> FilteredPorts { get; } = [];

    [ObservableProperty]
    private string _portSearch = string.Empty;

    [ObservableProperty]
    private bool _onlyListeningPorts;

    partial void OnPortSearchChanged(string value) => ApplyPortFilter();
    partial void OnOnlyListeningPortsChanged(bool value) => ApplyPortFilter();

    // --- US2: Firewall Quick Blocker ---
    public BulkObservableCollection<AppFirewallRule> FirewallRules { get; } = [];

    // --- US2: Network Diagnostics ---
    public ObservableCollection<AdapterSummaryInfo> AdapterSummaries { get; } = [];

    [ObservableProperty]
    private string _netDiagHost = "1.1.1.1";

    [ObservableProperty]
    private string _netDiagPort = "443";

    [ObservableProperty]
    private string _netDiagOutput = string.Empty;

    // --- US3: Scheduled Tasks Inspector ---
    public List<ScheduledTaskItem> AllScheduledTasks { get; } = [];
    public BulkObservableCollection<ScheduledTaskItem> FilteredScheduledTasks { get; } = [];

    [ObservableProperty]
    private string _taskSearch = string.Empty;

    [ObservableProperty]
    private bool _onlyTelemetryTasks = true;

    partial void OnTaskSearchChanged(string value) => ApplyTaskFilter();
    partial void OnOnlyTelemetryTasksChanged(bool value) => ApplyTaskFilter();

    // --- US3: Driver Store Manager ---
    public List<DriverPackageInfo> AllDrivers { get; } = [];
    public BulkObservableCollection<DriverPackageInfo> FilteredDrivers { get; } = [];

    [ObservableProperty]
    private string _driverSearch = string.Empty;

    [ObservableProperty]
    private bool _onlyOutdatedDrivers;

    [ObservableProperty]
    private string _driversSummary = string.Empty;

    partial void OnDriverSearchChanged(string value) => ApplyDriverFilter();
    partial void OnOnlyOutdatedDriversChanged(bool value) => ApplyDriverFilter();

    // --- US3: Crash & Event Logs ---
    public BulkObservableCollection<CrashEventEntry> CrashEvents { get; } = [];
    public BulkObservableCollection<MinidumpInfo> Minidumps { get; } = [];

    [ObservableProperty]
    private string _crashSummary = string.Empty;

    // =========================================================================
    // US2 Commands: Ports, Firewall, NetDiag
    // =========================================================================

    [RelayCommand]
    public async Task LoadPortsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var ports = await _networkInspector.GetActivePortsAsync();
            AllPorts.Clear();
            AllPorts.AddRange(ports);
            ApplyPortFilter();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Порты", "Ports"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyPortFilter()
    {
        var q = (PortSearch ?? string.Empty).Trim();
        var hasQuery = !string.IsNullOrEmpty(q);
        Span<char> numBuf = stackalloc char[16];
        var matched = new List<NetworkPortEntry>(Math.Min(AllPorts.Count, 400));

        foreach (var p in AllPorts)
        {
            if (OnlyListeningPorts && !p.State.Equals("Listen", StringComparison.OrdinalIgnoreCase) && !p.Protocol.Equals("UDP", StringComparison.OrdinalIgnoreCase))
                continue;
            if (hasQuery)
            {
                var isMatch = p.ProcessName.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || p.LocalAddress.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || p.Protocol.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || (p.LocalPort.TryFormat(numBuf, out var portLen) && numBuf[..portLen].Contains(q, StringComparison.OrdinalIgnoreCase))
                    || (p.ProcessId.TryFormat(numBuf, out var pidLen) && numBuf[..pidLen].Contains(q, StringComparison.OrdinalIgnoreCase));
                if (!isMatch) continue;
            }

            matched.Add(p);
            if (matched.Count >= 400) break;
        }

        FilteredPorts.ReplaceAll(matched);
    }

    [RelayCommand]
    private void CopyPortEndpoint(NetworkPortEntry? entry)
    {
        if (entry is null) return;
        try
        {
            System.Windows.Clipboard.SetText(entry.LocalEndpoint);
            _showSnackbar(L($"Скопировано: {entry.LocalEndpoint}", $"Copied: {entry.LocalEndpoint}"), null, null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
    }

    [RelayCommand]
    private void OpenPortProcessLocation(NetworkPortEntry? entry)
    {
        if (entry is null || string.IsNullOrWhiteSpace(entry.ExecutablePath) || !File.Exists(entry.ExecutablePath))
        {
            _showSnackbar(L("Путь к исполняемому файлу недоступен (системный процесс).", "Executable path unavailable (system process)."), null, null);
            return;
        }
        try
        {
            using var _ = Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{entry.ExecutablePath}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
    }

    [RelayCommand]
    private async Task KillPortProcessAsync(NetworkPortEntry? entry)
    {
        if (entry is null || entry.ProcessId <= 4)
        {
            _showSnackbar(L("Нельзя завершить системный процесс ядра.", "Cannot terminate kernel/system process."), null, null);
            return;
        }

        try
        {
            using var proc = Process.GetProcessById(entry.ProcessId);
            proc.Kill(entireProcessTree: false);
            _showSnackbar(L($"Процесс {entry.ProcessName} (PID {entry.ProcessId}) завершён.", $"Terminated {entry.ProcessName} (PID {entry.ProcessId})."), null, null);
            await LoadPortsAsync();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Завершение процесса", "Kill Process"));
        }
    }

    private async Task RefreshFirewallRulesCoreAsync()
    {
        var rules = await _firewallRules.GetManagedRulesAsync();
        FirewallRules.ReplaceAll(rules);
    }

    [RelayCommand]
    public async Task LoadFirewallRulesAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await RefreshFirewallRulesCoreAsync();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Брандмауэр", "Firewall"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AddFirewallBlockAppAsync()
    {
        if (IsBusy || _fileDialogs is null) return;
        var path = _fileDialogs.PickOpenExePath();
        if (string.IsNullOrWhiteSpace(path)) return;

        IsBusy = true;
        try
        {
            var (_, msg) = await _firewallRules.BlockApplicationAsync(path);
            _showSnackbar(msg, null, null);
            await RefreshFirewallRulesCoreAsync();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Брандмауэр", "Firewall"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ToggleFirewallRuleAsync(AppFirewallRule? rule)
    {
        if (rule is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var (_, msg) = await _firewallRules.SetRuleEnabledAsync(rule.RuleName, !rule.Enabled);
            _showSnackbar(msg, null, null);
            await RefreshFirewallRulesCoreAsync();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Брандмауэр", "Firewall"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RemoveFirewallRuleAsync(AppFirewallRule? rule)
    {
        if (rule is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var (_, msg) = await _firewallRules.RemoveApplicationRulesAsync(rule.RuleName);
            _showSnackbar(msg, null, null);
            await RefreshFirewallRulesCoreAsync();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Брандмауэр", "Firewall"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadAdapterSummariesAsync()
    {
        try
        {
            var list = await _networkInspector.GetAdapterSummariesAsync();
            AdapterSummaries.Clear();
            foreach (var a in list) AdapterSummaries.Add(a);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Адаптеры", "Adapters"));
        }
    }

    [RelayCommand]
    private async Task RunNetDiagPingAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        NetDiagOutput = L($"Выполняется ping {NetDiagHost}...\n", $"Pinging {NetDiagHost}...\n");
        try
        {
            var (_, output) = await _networkInspector.RunPingAsync(NetDiagHost);
            NetDiagOutput = output;
        }
        catch (Exception ex)
        {
            NetDiagOutput = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RunNetDiagTracerouteAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        NetDiagOutput = L($"Выполняется traceroute {NetDiagHost}...\n", $"Running traceroute to {NetDiagHost}...\n");
        try
        {
            var (_, output) = await _networkInspector.RunTracerouteAsync(NetDiagHost);
            NetDiagOutput = output;
        }
        catch (Exception ex)
        {
            NetDiagOutput = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RunNetDiagPortCheckAsync()
    {
        if (IsBusy) return;
        if (!int.TryParse(NetDiagPort?.Trim(), out var port))
        {
            NetDiagOutput = L("Укажите корректный номер порта (1–65535).", "Enter a valid port number (1–65535).");
            return;
        }

        IsBusy = true;
        NetDiagOutput = L($"Проверка TCP {NetDiagHost}:{port}...\n", $"Testing TCP {NetDiagHost}:{port}...\n");
        try
        {
            var (_, output) = await _networkInspector.TestTcpPortAsync(NetDiagHost, port);
            NetDiagOutput = output;
        }
        catch (Exception ex)
        {
            NetDiagOutput = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ResetNetworkStackAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        NetDiagOutput = L("Сброс Winsock, TCP/IP и кэша DNS...\n", "Resetting Winsock, TCP/IP, and DNS cache...\n");
        try
        {
            var (ok, msg) = await _networkInspector.ResetNetworkStackAsync();
            NetDiagOutput = msg;
            _showSnackbar(ok
                ? L("Сетевой стек сброшен. Перезагрузите ПК для завершения.", "Network stack reset. Restart PC to finalize.")
                : msg, null, null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Сброс сети", "Network Reset"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    // =========================================================================
    // US3 Commands: Scheduled Tasks, Drivers, Crash Diagnostics
    // =========================================================================

    [RelayCommand]
    public async Task LoadScheduledTasksAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var tasks = await _taskInspector.GetTasksAsync();
            AllScheduledTasks.Clear();
            AllScheduledTasks.AddRange(tasks);
            ApplyTaskFilter();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Планировщик задач", "Scheduled Tasks"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyTaskFilter()
    {
        var q = (TaskSearch ?? string.Empty).Trim();
        var matched = new List<ScheduledTaskItem>(Math.Min(AllScheduledTasks.Count, 300));
        foreach (var t in AllScheduledTasks)
        {
            if (OnlyTelemetryTasks && !t.IsTelemetryOrThirdParty) continue;
            if (!string.IsNullOrEmpty(q)
                && !t.TaskName.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !t.TaskPath.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !t.Author.Contains(q, StringComparison.OrdinalIgnoreCase))
                continue;

            matched.Add(t);
            if (matched.Count >= 300) break;
        }

        FilteredScheduledTasks.ReplaceAll(matched);
    }

    [RelayCommand]
    private async Task ToggleScheduledTaskAsync(ScheduledTaskItem? item)
    {
        if (item is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var targetEnabled = !item.IsEnabled;
            var (ok, msg) = await _taskInspector.SetTaskEnabledAsync(item.TaskPath, item.TaskName, targetEnabled);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var idx = AllScheduledTasks.IndexOf(item);
                if (idx >= 0)
                {
                    AllScheduledTasks[idx] = item with
                    {
                        IsEnabled = targetEnabled,
                        State = targetEnabled ? "Ready" : "Disabled"
                    };
                    ApplyTaskFilter();
                }
            }
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Планировщик задач", "Scheduled Tasks"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadDriversAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var drivers = await _driverStore.GetThirdPartyDriversAsync();
            AllDrivers.Clear();
            AllDrivers.AddRange(drivers);
            UpdateDriversSummary();
            ApplyDriverFilter();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Драйверы", "Drivers"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyDriverFilter()
    {
        var q = (DriverSearch ?? string.Empty).Trim();
        var matched = new List<DriverPackageInfo>(AllDrivers.Count);
        foreach (var d in AllDrivers)
        {
            if (OnlyOutdatedDrivers && !d.IsOutdatedDuplicate) continue;
            if (!string.IsNullOrEmpty(q)
                && !d.PublishedName.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !d.OriginalName.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !d.ProviderName.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !d.ClassName.Contains(q, StringComparison.OrdinalIgnoreCase))
                continue;

            matched.Add(d);
        }

        FilteredDrivers.ReplaceAll(matched);
    }

    [RelayCommand]
    private async Task DeleteDriverPackageAsync(DriverPackageInfo? driver)
    {
        if (driver is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _driverStore.DeleteDriverAsync(driver.PublishedName);
            AppendConsole(msg);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                AllDrivers.Remove(driver);
                UpdateDriversSummary();
                ApplyDriverFilter();
            }
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Драйверы", "Drivers"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportAllDriversAsync()
    {
        if (IsBusy) return;
        var backupDir = Path.Combine(AppDataPaths.GetRootDirectory(), "DriverBackups", $"Drivers_{DateTime.Now:yyyyMMdd_HHmmss}");
        IsBusy = true;
        AppendConsole(L($"=== Экспорт драйверов в {backupDir} ===", $"=== Exporting drivers to {backupDir} ==="));
        try
        {
            var (ok, msg) = await _driverStore.ExportAllDriversAsync(backupDir, line => AppendConsole(line.Text));
            AppendConsole(msg);
            _showSnackbar(msg, ok ? L("Открыть папку", "Open Folder") : null, ok
                ? () =>
                {
                    try { using var _ = Process.Start(new ProcessStartInfo("explorer.exe", backupDir) { UseShellExecute = true }); } catch { }
                }
                : null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Бэкап драйверов", "Driver Backup"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadCrashDiagnosticsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var eventsTask = _crashDiagnostics.GetRecentCrashEventsAsync(50);
            var dumpsTask = _crashDiagnostics.GetMinidumpsAsync();
            await Task.WhenAll(eventsTask, dumpsTask);

            CrashEvents.ReplaceAll(await eventsTask);
            Minidumps.ReplaceAll(await dumpsTask);

            UpdateCrashSummary();
        }
        catch (Exception ex)
        {
            ReportCommandError(ex, L("Сбои и журналы", "Crash & Event Logs"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportCrashReportAsync()
    {
        if (_fileDialogs is null) return;
        var path = _fileDialogs.PickSaveTextPath($"apritweaker-crash-report-{DateTime.Now:yyyyMMdd-HHmm}.txt");
        if (string.IsNullOrWhiteSpace(path)) return;

        try
        {
            var text = _crashDiagnostics.BuildDiagnosticReportText(CrashEvents, Minidumps);
            await File.WriteAllTextAsync(path, text, new UTF8Encoding(false));
            _showSnackbar(L($"Отчёт сохранён: {Path.GetFileName(path)}", $"Report saved: {Path.GetFileName(path)}"), null, null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
    }

    [RelayCommand]
    private void OpenMinidumpFolder()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump");
        if (!Directory.Exists(dir))
        {
            _showSnackbar(L("Папка C:\\Windows\\Minidump отсутствует (дампов BSOD нет).", "C:\\Windows\\Minidump does not exist (no BSOD dumps)."), null, null);
            return;
        }
        try
        {
            using var _ = Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
    }

    // =========================================================================
    // US5: Save Live Console Log (.txt)
    // =========================================================================

    private void UpdateBatterySummaryText()
    {
        if (BatteryHealth is null) return;
        var report = BatteryHealth;
        BatterySummaryText = report.HasBattery
            ? L(
                $"{report.DeviceName} · Здоровье: {report.HealthPercent:F1}% (износ {report.WearPercent:F1}%) · {report.FullChargeCapacityMwh} / {report.DesignCapacityMwh} mWh · Циклов: {report.CycleCount}",
                $"{report.DeviceName} · Health: {report.HealthPercent:F1}% (Wear {report.WearPercent:F1}%) · {report.FullChargeCapacityMwh} / {report.DesignCapacityMwh} mWh · Cycles: {report.CycleCount}")
            : L("Аккумулятор не обнаружен (настольный ПК или нет данных ACPI).", "No battery detected (desktop PC or ACPI unavailable).");
    }

    private void UpdateDriversSummary()
    {
        var dupCount = AllDrivers.Count(d => d.IsOutdatedDuplicate);
        DriversSummary = L(
            $"Сторонних пакетов: {AllDrivers.Count} | Устаревших дубликатов: {dupCount}",
            $"Third-party packages: {AllDrivers.Count} | Outdated duplicates: {dupCount}");
    }

    private void UpdateCrashSummary()
    {
        CrashSummary = L(
            $"Событий Critical/Error: {CrashEvents.Count} | Дампов Minidump: {Minidumps.Count}",
            $"Critical/Error events: {CrashEvents.Count} | Minidumps: {Minidumps.Count}");
    }

    private void RefreshPowerSuiteLocalizedText()
    {
        if (BatteryHealth is not null) UpdateBatterySummaryText();
        if (AllDrivers.Count > 0 || !string.IsNullOrEmpty(DriversSummary)) UpdateDriversSummary();
        if (CrashEvents.Count > 0 || Minidumps.Count > 0 || !string.IsNullOrEmpty(CrashSummary)) UpdateCrashSummary();
    }

    [RelayCommand]
    private async Task SaveConsoleLogAsync()
    {
        if (_fileDialogs is null) return;
        var path = _fileDialogs.PickSaveTextPath($"apritweaker-console-{DateTime.Now:yyyyMMdd-HHmm}.txt");
        if (string.IsNullOrWhiteSpace(path)) return;

        try
        {
            await File.WriteAllTextAsync(path, ConsoleOutput ?? string.Empty, new UTF8Encoding(false));
            _showSnackbar(L($"Лог сохранён: {Path.GetFileName(path)}", $"Console log saved: {Path.GetFileName(path)}"), null, null);
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
    }
}
