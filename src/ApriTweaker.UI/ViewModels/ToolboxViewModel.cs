using System.Collections.ObjectModel;
using System.Text;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public sealed partial class SelectableAppXViewModel : ObservableObject
{
    public AppXPackageInfo Info { get; }
    public string Name => Info.Name;
    public string PackageFullName => Info.PackageFullName;
    public string Version => Info.Version;
    public bool IsCritical => Info.IsCritical;
    public bool CanSelect => !Info.IsCritical;
    public string Category => Info.FriendlyCategory;

    [ObservableProperty]
    private bool _isSelected;

    public void NotifyLocalizedChanged() => OnPropertyChanged(nameof(Category));

    public SelectableAppXViewModel(AppXPackageInfo info)
    {
        Info = info;
    }
}

public sealed partial class DnsItemViewModel : ObservableObject
{
    public DnsProviderInfo Provider { get; }
    public string Name => Provider.Name;
    public string Description => Provider.Description;
    public string PrimaryIpv4 => Provider.PrimaryIpv4;
    public string SecondaryIpv4 => Provider.SecondaryIpv4;
    public bool BlocksAds => Provider.BlocksAdsOrMalware;

    [ObservableProperty]
    private string _latencyLabel = "—";

    public DnsItemViewModel(DnsProviderInfo provider)
    {
        Provider = provider;
    }
}

public enum DebloatTab
{
    AppX,
    Win32Programs,
    DeepDebloat
}

public enum ToolboxTab
{
    Maintenance,
    Cleaner,
    Startup,
    Services,
    Features,
    Winget,
    EnvPath,
    ScheduledTasks,
    Drivers,
    EventLogs,
    ContextMenu,
    DiskAnalyzer,
    Hardware
}

public sealed partial class ServiceInspectorItemViewModel : ObservableObject
{
    public WindowsServiceItemInfo Info { get; }
    public string ServiceName => Info.ServiceName;
    public string DisplayName => Info.DisplayName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LocalizedStatusLabel))]
    private string _statusLabel;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ActionToggleLabel))]
    private bool _isRunning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StartModeLabel))]
    private ApriTweaker.Core.Enums.ServiceStartModeValue _startMode;

    public string ActionToggleLabel => AppLocalization.Pick(
        IsRunning ? "Стоп" : "Старт",
        IsRunning ? "Stop" : "Start");

    public string StartModeLabel => AppLocalization.CurrentLanguage == "en"
        ? StartMode switch
        {
            ApriTweaker.Core.Enums.ServiceStartModeValue.Automatic => "Auto",
            ApriTweaker.Core.Enums.ServiceStartModeValue.Disabled => "Disabled",
            _ => "Manual"
        }
        : StartMode switch
        {
            ApriTweaker.Core.Enums.ServiceStartModeValue.Automatic => "Авто",
            ApriTweaker.Core.Enums.ServiceStartModeValue.Disabled => "Отключена",
            _ => "Вручную"
        };

    public string LocalizedStatusLabel => StatusLabel switch
    {
        "Работает" or "Running" => AppLocalization.Pick("Работает", "Running"),
        "Остановлена" or "Stopped" => AppLocalization.Pick("Остановлена", "Stopped"),
        "Пауза" or "Paused" => AppLocalization.Pick("Пауза", "Paused"),
        _ => StatusLabel
    };

    public void NotifyLocalizedChanged()
    {
        OnPropertyChanged(nameof(ActionToggleLabel));
        OnPropertyChanged(nameof(StartModeLabel));
        OnPropertyChanged(nameof(LocalizedStatusLabel));
        OnPropertyChanged(nameof(StatusLabel));
    }

    public ServiceInspectorItemViewModel(WindowsServiceItemInfo info)
    {
        Info = info;
        _statusLabel = info.StatusLabel;
        _isRunning = info.IsRunning;
        _startMode = info.StartMode;
    }
}

public enum NetworkTab
{
    Dns,
    Hosts,
    Ports,
    Firewall,
    Diagnostics
}

public sealed partial class CleanupItemViewModel : ObservableObject
{
    public CleanupTargetInfo Info { get; }
    public string Id => Info.Id;
    public string Title => Info.Title;
    public string Description => Info.Description;
    public string PathDisplay => Info.PathDisplay;
    public long SizeBytes => Info.SizeBytes;
    public int FileCount => Info.FileCount;
    public string SizeLabel => FormatBytes(Info.SizeBytes);

    [ObservableProperty]
    private bool _isSelected = true;

    public CleanupItemViewModel(CleanupTargetInfo info)
    {
        Info = info;
    }

    public void NotifyLocalizedChanged() => OnPropertyChanged(nameof(SizeLabel));

    public static string FormatBytes(long bytes)
    {
        var isEn = AppLocalization.CurrentLanguage == "en";
        if (bytes >= 1024L * 1024 * 1024) return string.Format(System.Globalization.CultureInfo.InvariantCulture, isEn ? "{0:F2} GB" : "{0:F2} ГБ", bytes / (1024d * 1024 * 1024));
        if (bytes >= 1024L * 1024) return string.Format(System.Globalization.CultureInfo.InvariantCulture, isEn ? "{0:F1} MB" : "{0:F1} МБ", bytes / (1024d * 1024));
        if (bytes >= 1024L) return string.Format(System.Globalization.CultureInfo.InvariantCulture, isEn ? "{0:F0} KB" : "{0:F0} КБ", bytes / 1024d);
        return isEn ? $"{bytes} B" : $"{bytes} Б";
    }
}

public sealed partial class StartupItemViewModel : ObservableObject
{
    public StartupEntryInfo Info { get; }
    public string Name => Info.Name;
    public string Command => Info.Command;
    public string ScopeLabel => Info.ScopeLabel;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggle))]
    private bool _isUpdating;

    public bool CanToggle => !IsUpdating;

    public void NotifyLocalizedChanged() => OnPropertyChanged(nameof(ScopeLabel));

    public StartupItemViewModel(StartupEntryInfo info)
    {
        Info = info;
        _isEnabled = info.IsEnabled;
    }
}

public sealed partial class FeatureItemViewModel : ObservableObject
{
    public WindowsFeatureInfo Info { get; }
    public string FeatureName => Info.FeatureName;
    public string DisplayName => Info.DisplayName;
    public string Description => Info.Description;
    public bool RestartRequired => Info.RestartRequired;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggle))]
    private bool _isUpdating;

    public bool CanToggle => !IsUpdating;

    public void RefreshIsEnabledBinding() => OnPropertyChanged(nameof(IsEnabled));

    public FeatureItemViewModel(WindowsFeatureInfo info)
    {
        Info = info;
        _isEnabled = info.IsEnabled;
    }
}

public sealed partial class ToolboxViewModel : ObservableObject
{
    private readonly ToolboxServices _toolbox;
    private readonly SystemCleanerService _cleaner;
    private readonly HostsFileService _hosts;
    private readonly EnvironmentPathService _envPath;
    private readonly IRestorePointService _restorePoints;
    private readonly IFileDialogService? _fileDialogs;
    private readonly Func<Task>? _onRestorePointCreated;
    private readonly Action<string, string?, Action?> _showSnackbar;
    private readonly StringBuilder _consoleBuffer = new();
    private HashSet<string> _installedWingetIds = new(StringComparer.OrdinalIgnoreCase);
    private bool _isLoadingPath;

    public ObservableCollection<SelectableAppXViewModel> AppXPackages { get; } = [];
    public ObservableCollection<SelectableAppXViewModel> FilteredAppXPackages { get; } = [];
    public ObservableCollection<NetworkAdapterDnsInfo> Adapters { get; } = [];
    public ObservableCollection<DnsItemViewModel> DnsProviders { get; } = [];
    public ObservableCollection<HostsEntry> HostsEntries { get; } = [];
    public ObservableCollection<FeatureItemViewModel> OptionalFeatures { get; } = [];
    public ObservableCollection<WingetAppInfo> WingetApps { get; } = [];
    public ObservableCollection<WingetAppInfo> FilteredWingetApps { get; } = [];
    public ObservableCollection<WingetAppInfo> OnlineWingetResults { get; } = [];
    public ObservableCollection<StartupItemViewModel> StartupEntries { get; } = [];
    public ObservableCollection<StartupItemViewModel> FilteredStartupEntries { get; } = [];
    public ObservableCollection<CleanupItemViewModel> CleanupTargets { get; } = [];
    public ObservableCollection<ServiceInspectorItemViewModel> AllServices { get; } = [];
    public ObservableCollection<ServiceInspectorItemViewModel> FilteredServices { get; } = [];
    public ObservableCollection<PowerPlanInfo> PowerPlans { get; } = [];
    public ObservableCollection<PathEntryInfo> PathEntries { get; } = [];
    public ObservableCollection<InstalledWin32AppInfo> AllWin32Apps { get; } = [];
    public ObservableCollection<InstalledWin32AppInfo> FilteredWin32Apps { get; } = [];

    [ObservableProperty]
    private DebloatTab _activeDebloatTab = DebloatTab.AppX;

    [ObservableProperty]
    private string _win32Search = string.Empty;

    [ObservableProperty]
    private string _startupSearch = string.Empty;

    [ObservableProperty]
    private string _newPathInput = string.Empty;

    [ObservableProperty]
    private string _servicesSearch = string.Empty;

    [ObservableProperty]
    private bool _showRunningServicesOnly;

    [ObservableProperty]
    private string _totalReclaimableText = "Нажмите «Сканировать» для анализа размера кэшей";

    [ObservableProperty]
    private ToolboxTab _activeTab = ToolboxTab.Maintenance;

    [ObservableProperty]
    private NetworkTab _activeNetworkTab = NetworkTab.Dns;

    [ObservableProperty]
    private bool _isTelemetryHostsBlocked;

    [ObservableProperty]
    private string _newHostIp = "0.0.0.0";

    [ObservableProperty]
    private string _newHostDomain = string.Empty;

    [ObservableProperty]
    private string _newHostComment = string.Empty;

    [ObservableProperty]
    private NetworkAdapterDnsInfo? _selectedAdapter;

    [ObservableProperty]
    private string _appXSearch = string.Empty;

    [ObservableProperty]
    private string _wingetSearch = string.Empty;

    [ObservableProperty]
    private string _customWingetId = string.Empty;

    [ObservableProperty]
    private string _wingetOnlineQuery = string.Empty;

    [ObservableProperty]
    private bool _hasOnlineWingetResults;

    [ObservableProperty]
    private string _installedWingetSummary = string.Empty;

    [ObservableProperty]
    private bool _hideCriticalAppX = true;

    [ObservableProperty]
    private string _consoleOutput = "Консоль обслуживания готова к работе.\n";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    public ToolboxViewModel(
        ToolboxServices toolbox,
        IRestorePointService restorePoints,
        Action<string, string?, Action?> showSnackbar,
        SystemCleanerService? cleaner = null,
        HostsFileService? hosts = null,
        EnvironmentPathService? envPath = null,
        IFileDialogService? fileDialogs = null,
        Func<Task>? onRestorePointCreated = null,
        INetworkInspectorService? networkInspector = null,
        IFirewallRuleService? firewallRules = null,
        IScheduledTaskInspectorService? taskInspector = null,
        IDriverStoreService? driverStore = null,
        ICrashDiagnosticsService? crashDiagnostics = null,
        ISystemRepairService? systemRepair = null,
        IContextMenuService? contextMenu = null,
        IDiskAnalyzerService? diskAnalyzer = null,
        IBatteryHealthService? batteryHealth = null,
        IMsiModeService? msiMode = null)
    {
        _toolbox = toolbox;
        _cleaner = cleaner ?? new SystemCleanerService();
        _hosts = hosts ?? new HostsFileService();
        _envPath = envPath ?? new EnvironmentPathService();
        _restorePoints = restorePoints;
        _showSnackbar = showSnackbar;
        _fileDialogs = fileDialogs;
        _onRestorePointCreated = onRestorePointCreated;
        var fallbackRunner = new ApriTweaker.Engine.Operations.ProcessCommandRunner();
        var fallbackRegistry = new ApriTweaker.Engine.Registry.WindowsRegistryAccessor();
        _networkInspector = networkInspector ?? new NetworkInspectorService(fallbackRunner);
        _firewallRules = firewallRules ?? new FirewallRuleService(fallbackRunner);
        _taskInspector = taskInspector ?? new ScheduledTaskInspectorService(fallbackRunner);
        _driverStore = driverStore ?? new DriverStoreService(fallbackRunner);
        _crashDiagnostics = crashDiagnostics ?? new CrashDiagnosticsService(fallbackRunner);
        _systemRepair = systemRepair ?? new SystemRepairService(fallbackRegistry, fallbackRunner);
        _contextMenu = contextMenu ?? new ContextMenuService(fallbackRegistry);
        _diskAnalyzer = diskAnalyzer ?? new DiskAnalyzerService();
        _batteryHealthService = batteryHealth ?? new BatteryHealthService(fallbackRunner);
        _msiMode = msiMode ?? new MsiModeService(fallbackRegistry);

        _consoleOutput = L("Консоль обслуживания готова к работе.\n", "Maintenance console is ready.\n");
        RefreshLocalizedCatalog();
    }

    private static string L(string ru, string en) => AppLocalization.Pick(ru, en);

    private void ReportCommandError(Exception ex, string? context = null)
    {
        var msg = string.IsNullOrWhiteSpace(context) ? ex.Message : $"{context}: {ex.Message}";
        AppendConsole($"[Error] {msg}");
        _showSnackbar(msg, null, null);
    }

    private void RunSafe(Task task, string context)
    {
        _ = ObserveAsync(task, context);
    }

    private async Task ObserveAsync(Task task, string context)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation
        }
        catch (Exception ex)
        {
            _showSnackbar($"{context}: {ex.Message}", null, null);
        }
    }

    public void RefreshLocalizedCatalog()
    {
        var lang = AppLocalization.CurrentLanguage;
        var latencies = DnsProviders.ToDictionary(d => d.Provider.Id, d => d.LatencyLabel, StringComparer.OrdinalIgnoreCase);
        DnsProviders.Clear();
        foreach (var dns in ToolboxCatalog.GetDnsProviders(lang))
        {
            var vm = new DnsItemViewModel(dns);
            if (latencies.TryGetValue(dns.Id, out var lat))
            {
                vm.LatencyLabel = lat is "Недоступен" or "Unreachable"
                    ? L("Недоступен", "Unreachable")
                    : lat;
            }
            DnsProviders.Add(vm);
        }

        var featStates = OptionalFeatures.ToDictionary(f => f.FeatureName, f => f.IsEnabled, StringComparer.OrdinalIgnoreCase);
        OptionalFeatures.Clear();
        foreach (var feature in ToolboxCatalog.GetOptionalFeatures(lang))
        {
            var vm = new FeatureItemViewModel(feature);
            if (featStates.TryGetValue(feature.FeatureName, out var enabled)) vm.IsEnabled = enabled;
            OptionalFeatures.Add(vm);
        }

        RefreshWingetCatalogOnly(lang);

        foreach (var svc in AllServices)
        {
            svc.NotifyLocalizedChanged();
        }
        foreach (var appx in AppXPackages)
        {
            appx.NotifyLocalizedChanged();
        }
        foreach (var st in StartupEntries)
        {
            st.NotifyLocalizedChanged();
        }
        if (PathEntries.Count > 0)
        {
            var pathSnapshot = PathEntries.ToList();
            PathEntries.Clear();
            foreach (var p in pathSnapshot)
            {
                PathEntries.Add(p);
            }
        }
        ApplyWin32Filter();
        if (_consoleBuffer.Length == 0)
        {
            ConsoleOutput = L("Консоль обслуживания готова к работе.\n", "Maintenance console is ready.\n");
        }

        if (CleanupTargets.Count > 0)
        {
            long total = 0;
            foreach (var c in CleanupTargets)
            {
                c.NotifyLocalizedChanged();
                total += c.SizeBytes;
            }
            TotalReclaimableText = L(
                $"Доступно для очистки: {CleanupItemViewModel.FormatBytes(total)}",
                $"Reclaimable space: {CleanupItemViewModel.FormatBytes(total)}");
        }
        else
        {
            TotalReclaimableText = L("Нажмите «Сканировать» для анализа размера кэшей", "Click \"Scan\" to analyze cache sizes");
        }

        RefreshPowerSuiteLocalizedText();
    }

    public void Cleanup()
    {
        var cts = Interlocked.Exchange(ref _diskScanCts, null);
        if (cts is not null)
        {
            try { cts.Cancel(); } catch { }
            try { cts.Dispose(); } catch { }
        }
    }

    private void RefreshWingetCatalogOnly(string? language = null)
    {
        var lang = language ?? AppLocalization.CurrentLanguage;
        WingetApps.Clear();
        foreach (var app in ToolboxCatalog.GetEssentialWingetApps(lang))
        {
            WingetApps.Add(app with { IsInstalled = _installedWingetIds.Contains(app.Id) });
        }
        ApplyWingetFilter();
        UpdateInstalledWingetSummary();
    }

    private void UpdateInstalledWingetSummary()
    {
        if (_installedWingetIds.Count == 0)
        {
            InstalledWingetSummary = string.Empty;
            return;
        }
        var catalogHits = WingetApps.Count(w => w.IsInstalled);
        InstalledWingetSummary = L(
            $"Установлено на ПК: {_installedWingetIds.Count} (в каталоге: {catalogHits})",
            $"Installed on PC: {_installedWingetIds.Count} (in catalog: {catalogHits})");
    }

    partial void OnAppXSearchChanged(string value) => ApplyAppXFilter();
    partial void OnHideCriticalAppXChanged(bool value) => ApplyAppXFilter();
    partial void OnWingetSearchChanged(string value) => ApplyWingetFilter();
    partial void OnServicesSearchChanged(string value) => ApplyServicesFilter();
    partial void OnShowRunningServicesOnlyChanged(bool value) => ApplyServicesFilter();
    partial void OnWin32SearchChanged(string value) => ApplyWin32Filter();
    partial void OnStartupSearchChanged(string value) => ApplyStartupFilter();

    private void ApplyStartupFilter()
    {
        FilteredStartupEntries.Clear();
        foreach (var item in StartupEntries)
        {
            if (string.IsNullOrWhiteSpace(StartupSearch)
                || item.Name.Contains(StartupSearch, StringComparison.OrdinalIgnoreCase)
                || item.Command.Contains(StartupSearch, StringComparison.OrdinalIgnoreCase))
            {
                FilteredStartupEntries.Add(item);
            }
        }
    }

    private void ApplyWin32Filter()
    {
        FilteredWin32Apps.Clear();
        foreach (var app in AllWin32Apps)
        {
            if (string.IsNullOrWhiteSpace(Win32Search)
                || app.DisplayName.Contains(Win32Search, StringComparison.OrdinalIgnoreCase)
                || app.Publisher.Contains(Win32Search, StringComparison.OrdinalIgnoreCase))
            {
                FilteredWin32Apps.Add(app);
            }
        }
    }

    [RelayCommand]
    private void SelectDebloatTab(DebloatTab tab)
    {
        ActiveDebloatTab = tab;
        if (tab == DebloatTab.Win32Programs)
        {
            if (AllWin32Apps.Count == 0)
            {
                RunSafe(LoadWin32AppsAsync(), "Win32");
            }
            else
            {
                ApplyWin32Filter();
            }
        }
    }

    private bool _isLoadingWin32;
    private bool _isLoadingServices;
    private bool _isScanningCleaner;
    private bool _isLoadingAppX;
    private bool _isLoadingFeatures;
    private bool _isLoadingPowerPlans;
    private bool _isLoadingStartup;
    private bool _isLoadingDns;
    private bool _isLoadingHosts;

    [RelayCommand]
    public async Task LoadWin32AppsAsync()
    {
        if (_isLoadingWin32) return;
        _isLoadingWin32 = true;
        try
        {
            var list = await _toolbox.GetInstalledWin32AppsAsync();
            AllWin32Apps.Clear();
            foreach (var app in list) AllWin32Apps.Add(app);
            ApplyWin32Filter();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingWin32 = false;
        }
    }

    [RelayCommand]
    private void UninstallWin32App(InstalledWin32AppInfo? app)
    {
        if (app is null) return;
        var (_, msg) = _toolbox.LaunchWin32Uninstaller(app);
        _showSnackbar(msg, null, null);
    }

    private void ApplyServicesFilter()
    {
        FilteredServices.Clear();
        foreach (var svc in AllServices)
        {
            if (ShowRunningServicesOnly && !svc.IsRunning) continue;
            if (!string.IsNullOrWhiteSpace(ServicesSearch)
                && !svc.DisplayName.Contains(ServicesSearch, StringComparison.OrdinalIgnoreCase)
                && !svc.ServiceName.Contains(ServicesSearch, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            FilteredServices.Add(svc);
        }
    }

    private void ApplyWingetFilter()
    {
        FilteredWingetApps.Clear();
        foreach (var app in WingetApps)
        {
            if (string.IsNullOrWhiteSpace(WingetSearch)
                || app.Name.Contains(WingetSearch, StringComparison.OrdinalIgnoreCase)
                || app.Category.Contains(WingetSearch, StringComparison.OrdinalIgnoreCase)
                || app.Id.Contains(WingetSearch, StringComparison.OrdinalIgnoreCase))
            {
                FilteredWingetApps.Add(app);
            }
        }
    }

    [RelayCommand]
    private async Task InstallCustomWingetIdAsync()
    {
        var id = CustomWingetId.Trim();
        if (!ToolboxServices.IsValidWingetId(id))
        {
            _showSnackbar(L("Введите корректный Winget ID без пробелов и кавычек (например: Valve.Steam).", "Enter a valid Winget ID without spaces or quotes (e.g., Valve.Steam)."), null, null);
            return;
        }
        await InstallWingetAppAsync(new WingetAppInfo(id, id, L("Пользовательский", "Custom"), string.Empty));
    }

    [RelayCommand]
    private void SelectNetworkTab(NetworkTab tab)
    {
        ActiveNetworkTab = tab;
        if (tab == NetworkTab.Hosts && HostsEntries.Count == 0)
        {
            RunSafe(LoadHostsAsync(), "hosts");
        }
        else if (tab == NetworkTab.Ports && AllPorts.Count == 0)
        {
            RunSafe(LoadPortsAsync(), L("Порты", "Ports"));
        }
        else if (tab == NetworkTab.Firewall && FirewallRules.Count == 0)
        {
            RunSafe(LoadFirewallRulesAsync(), L("Брандмауэр", "Firewall"));
        }
        else if (tab == NetworkTab.Diagnostics && AdapterSummaries.Count == 0)
        {
            RunSafe(LoadAdapterSummariesAsync(), L("Диагностика сети", "Network Diagnostics"));
        }
    }

    [RelayCommand]
    public async Task LoadHostsAsync()
    {
        if (_isLoadingHosts) return;
        _isLoadingHosts = true;
        try
        {
            await RefreshHostsCoreAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingHosts = false;
        }
    }

    private async Task RefreshHostsCoreAsync()
    {
        var (entries, hasBlock) = await _hosts.ReadAsync();
        HostsEntries.Clear();
        foreach (var e in entries) HostsEntries.Add(e);
        IsTelemetryHostsBlocked = hasBlock;
        OnPropertyChanged(nameof(IsTelemetryHostsBlocked));
    }

    [RelayCommand]
    private async Task ToggleHostsTelemetryAsync(bool? target)
    {
        if (IsBusy)
        {
            OnPropertyChanged(nameof(IsTelemetryHostsBlocked));
            return;
        }
        IsBusy = true;
        var enable = target ?? !IsTelemetryHostsBlocked;
        try
        {
            await _hosts.SetTelemetryBlockAsync(enable);
            await RefreshHostsCoreAsync();
            _showSnackbar(enable
                ? L("Блокировка доменов телеметрии добавлена в hosts.", "Telemetry domains block added to hosts.")
                : L("Блок телеметрии удалён из hosts.", "Telemetry block removed from hosts."), null, null);
        }
        catch (Exception ex)
        {
            try { await RefreshHostsCoreAsync(); } catch { }
            _showSnackbar(L($"Ошибка записи hosts (нужны права Admin): {ex.Message}", $"Failed to write hosts (Admin rights required): {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task AddHostEntryAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await _hosts.AddEntryAsync(NewHostIp, NewHostDomain, NewHostComment);
            NewHostDomain = string.Empty;
            NewHostComment = string.Empty;
            await RefreshHostsCoreAsync();
            _showSnackbar(L("Запись добавлена в hosts.", "Entry added to hosts."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(L($"Не удалось добавить в hosts: {ex.Message}", $"Failed to add hosts entry: {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RemoveHostEntryAsync(HostsEntry? entry)
    {
        if (entry is null || IsBusy) return;
        IsBusy = true;
        try
        {
            await _hosts.RemoveEntryAsync(entry);
            await RefreshHostsCoreAsync();
            _showSnackbar(L($"Запись {entry.HostName} удалена из hosts.", $"Removed {entry.HostName} from hosts."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(L($"Ошибка удаления из hosts: {ex.Message}", $"Failed to remove hosts entry: {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RestoreHostsBaselineAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var restored = await _hosts.RestoreBaselineAsync();
            await RefreshHostsCoreAsync();
            _showSnackbar(restored
                ? L("Файл hosts восстановлен из бэкапа.", "Restored hosts file from baseline backup.")
                : L("Резервная копия hosts пока не создавалась.", "No baseline hosts backup exists yet."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(L($"Ошибка восстановления hosts: {ex.Message}", $"Failed to restore hosts: {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void SelectTab(ToolboxTab tab)
    {
        ActiveTab = tab;
        if (tab == ToolboxTab.Startup)
        {
            if (StartupEntries.Count == 0)
            {
                RunSafe(LoadStartupAsync(), L("Автозагрузка", "Startup"));
            }
            else
            {
                ApplyStartupFilter();
            }
        }
        else if (tab == ToolboxTab.Features)
        {
            RunSafe(LoadFeaturesAsync(), L("Компоненты Windows", "Windows features"));
        }
        else if (tab == ToolboxTab.Cleaner && CleanupTargets.Count == 0)
        {
            RunSafe(ScanCleanerAsync(), L("Очистка", "Cleaner"));
        }
        else if (tab == ToolboxTab.Services && AllServices.Count == 0)
        {
            RunSafe(LoadServicesAsync(), L("Службы", "Services"));
        }
        else if (tab == ToolboxTab.EnvPath && PathEntries.Count == 0)
        {
            RunSafe(LoadPathEntriesAsync(), "PATH");
        }
        else if (tab == ToolboxTab.Winget && _installedWingetIds.Count == 0)
        {
            RunSafe(RefreshInstalledWingetAsync(), "Winget");
        }
        else if (tab == ToolboxTab.ScheduledTasks && AllScheduledTasks.Count == 0)
        {
            RunSafe(LoadScheduledTasksAsync(), L("Планировщик задач", "Scheduled Tasks"));
        }
        else if (tab == ToolboxTab.Drivers && AllDrivers.Count == 0)
        {
            RunSafe(LoadDriversAsync(), L("Драйверы", "Drivers"));
        }
        else if (tab == ToolboxTab.EventLogs && CrashEvents.Count == 0 && Minidumps.Count == 0)
        {
            RunSafe(LoadCrashDiagnosticsAsync(), L("Сбои и журналы", "Crash & Event Logs"));
        }
        else if (tab == ToolboxTab.ContextMenu && ContextMenuEntries.Count == 0)
        {
            RunSafe(LoadContextMenuEntriesAsync(), L("Контекстное меню", "Context Menu"));
        }
        else if (tab == ToolboxTab.Hardware && BatteryHealth is null && PciMsiDevices.Count == 0)
        {
            RunSafe(LoadHardwareInspectorsAsync(), L("Батарея и MSI-Mode", "Battery & MSI-Mode"));
        }
    }

    [RelayCommand]
    public async Task LoadPathEntriesAsync()
    {
        if (_isLoadingPath) return;
        _isLoadingPath = true;
        try
        {
            await RefreshPathEntriesCoreAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingPath = false;
        }
    }

    private async Task RefreshPathEntriesCoreAsync()
    {
        var entries = await Task.Run(() => _envPath.GetAllEntries());
        PathEntries.Clear();
        foreach (var entry in entries) PathEntries.Add(entry);
    }

    [RelayCommand]
    private async Task AddUserPathAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var raw = NewPathInput;
            await Task.Run(() => _envPath.AddEntry(raw, EnvironmentVariableTarget.User));
            NewPathInput = string.Empty;
            await RefreshPathEntriesCoreAsync();
            _showSnackbar(L("Путь добавлен в пользовательский PATH.", "Path added to User PATH."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(L($"Ошибка добавления в PATH: {ex.Message}", $"Failed to add PATH entry: {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RemovePathEntryAsync(PathEntryInfo? entry)
    {
        if (entry is null || IsBusy) return;
        IsBusy = true;
        try
        {
            await Task.Run(() => _envPath.RemoveEntry(entry.RawPath, entry.Target));
            await RefreshPathEntriesCoreAsync();
            _showSnackbar(L($"Путь удалён из {entry.ScopeLabel} PATH.", $"Removed path from {entry.ScopeLabel} PATH."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(L($"Ошибка изменения PATH (для System нужны права Admin): {ex.Message}", $"Failed to edit PATH (Admin required for System): {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CleanDeadUserPathsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var removed = await Task.Run(() => _envPath.CleanDeadEntries(EnvironmentVariableTarget.User));
            await RefreshPathEntriesCoreAsync();
            _showSnackbar(removed > 0
                ? L($"Удалено несуществующих путей: {removed}.", $"Removed {removed} missing paths.")
                : L("Битых путей в User PATH не найдено.", "No broken paths found in User PATH."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(L($"Ошибка очистки PATH: {ex.Message}", $"Failed to clean PATH: {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadPowerPlansAsync()
    {
        if (_isLoadingPowerPlans) return;
        _isLoadingPowerPlans = true;
        try
        {
            var list = await _toolbox.GetPowerPlansAsync();
            PowerPlans.Clear();
            foreach (var p in list) PowerPlans.Add(p);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingPowerPlans = false;
        }
    }

    [RelayCommand]
    private async Task SetActivePowerPlanAsync(PowerPlanInfo? plan)
    {
        if (plan is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _toolbox.SetActivePowerPlanAsync(plan.Guid);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var list = await _toolbox.GetPowerPlansAsync();
                PowerPlans.Clear();
                foreach (var p in list) PowerPlans.Add(p);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadServicesAsync()
    {
        if (_isLoadingServices) return;
        _isLoadingServices = true;
        try
        {
            var list = await _toolbox.GetWindowsServicesAsync();
            AllServices.Clear();
            foreach (var s in list) AllServices.Add(new ServiceInspectorItemViewModel(s));
            ApplyServicesFilter();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingServices = false;
        }
    }

    [RelayCommand]
    private async Task ToggleServiceRunningAsync(ServiceInspectorItemViewModel? item)
    {
        if (item is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var targetStart = !item.IsRunning;
            var (ok, msg) = await _toolbox.ToggleWindowsServiceStateAsync(item.ServiceName, targetStart);
            if (ok)
            {
                item.IsRunning = targetStart;
                item.StatusLabel = targetStart ? L("Работает", "Running") : L("Остановлена", "Stopped");
            }
            _showSnackbar(msg, null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SetServiceAutoAsync(ServiceInspectorItemViewModel? item) =>
        await ChangeServiceModeAsync(item, ApriTweaker.Core.Enums.ServiceStartModeValue.Automatic);

    [RelayCommand]
    private async Task SetServiceManualAsync(ServiceInspectorItemViewModel? item) =>
        await ChangeServiceModeAsync(item, ApriTweaker.Core.Enums.ServiceStartModeValue.Manual);

    [RelayCommand]
    private async Task SetServiceDisabledAsync(ServiceInspectorItemViewModel? item) =>
        await ChangeServiceModeAsync(item, ApriTweaker.Core.Enums.ServiceStartModeValue.Disabled);

    private async Task ChangeServiceModeAsync(ServiceInspectorItemViewModel? item, ApriTweaker.Core.Enums.ServiceStartModeValue mode)
    {
        if (item is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _toolbox.SetWindowsServiceModeAsync(item.ServiceName, mode);
            if (ok) item.StartMode = mode;
            _showSnackbar(msg, null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task ScanCleanerAsync()
    {
        if (_isScanningCleaner) return;
        _isScanningCleaner = true;
        try
        {
            await RefreshCleanerCoreAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isScanningCleaner = false;
        }
    }

    private async Task RefreshCleanerCoreAsync()
    {
        var targets = await _cleaner.ScanAsync();
        CleanupTargets.Clear();
        long totalBytes = 0;
        foreach (var t in targets)
        {
            CleanupTargets.Add(new CleanupItemViewModel(t));
            totalBytes += t.SizeBytes;
        }
        TotalReclaimableText = L($"Доступно для очистки: {CleanupItemViewModel.FormatBytes(totalBytes)}", $"Reclaimable space: {CleanupItemViewModel.FormatBytes(totalBytes)}");
    }

    [RelayCommand]
    private async Task RunCleanerAsync()
    {
        if (IsBusy) return;
        var ids = CleanupTargets.Where(c => c.IsSelected).Select(c => c.Id).ToList();
        if (ids.Count == 0)
        {
            _showSnackbar(L("Выберите хотя бы одну категорию для очистки.", "Select at least one cleanup category."), null, null);
            return;
        }

        IsBusy = true;
        try
        {
            AppendConsole(L($"> Очистка выбранных кэшей ({ids.Count} категорий)...", $"> Cleaning selected caches ({ids.Count} categories)..."));
            var (freed, deleted) = await _cleaner.CleanAsync(ids);
            var freedLabel = CleanupItemViewModel.FormatBytes(freed);
            AppendConsole(L($"[Очищено файлов: {deleted}, освобождено: {freedLabel}]", $"[Deleted files: {deleted}, freed: {freedLabel}]"));
            _showSnackbar(L($"Освобождено {freedLabel} (удалено файлов: {deleted}).", $"Freed {freedLabel} ({deleted} files removed)."), null, null);
            await RefreshCleanerCoreAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void SelectAllCleaner()
    {
        foreach (var t in CleanupTargets) t.IsSelected = true;
    }

    [RelayCommand]
    private void ClearCleanerSelection()
    {
        foreach (var t in CleanupTargets) t.IsSelected = false;
    }

    [RelayCommand]
    public async Task LoadStartupAsync()
    {
        if (_isLoadingStartup) return;
        _isLoadingStartup = true;
        try
        {
            var list = await _toolbox.GetStartupEntriesAsync();
            StartupEntries.Clear();
            foreach (var item in list) StartupEntries.Add(new StartupItemViewModel(item));
            ApplyStartupFilter();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingStartup = false;
        }
    }

    [RelayCommand]
    private void OpenStartupLocation(StartupItemViewModel? item) => OpenCommandFileLocation(item?.Command);

    [RelayCommand]
    private void OpenWin32Location(InstalledWin32AppInfo? app) => OpenCommandFileLocation(app?.UninstallCommand);

    private void OpenCommandFileLocation(string? command)
    {
        if (string.IsNullOrWhiteSpace(command)) return;
        var exePath = ExtractExecutablePath(command);
        if (string.IsNullOrWhiteSpace(exePath) || !System.IO.File.Exists(exePath))
        {
            _showSnackbar(L("Не удалось найти файл на диске.", "Could not locate executable file on disk."), null, null);
            return;
        }
        try
        {
            var explorerExe = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            using var _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(explorerExe, $"/select,\"{exePath}\"")
            {
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
    }

    public static string? ExtractExecutablePath(string rawCommand)
    {
        var trimmed = rawCommand.Trim();
        if (string.IsNullOrWhiteSpace(trimmed)) return null;

        if (trimmed.StartsWith('"'))
        {
            var endQuote = trimmed.IndexOf('"', 1);
            if (endQuote > 1) return Environment.ExpandEnvironmentVariables(trimmed[1..endQuote]);
        }

        var searchPos = 0;
        while (searchPos < trimmed.Length)
        {
            var exeIdx = trimmed.IndexOf(".exe", searchPos, StringComparison.OrdinalIgnoreCase);
            if (exeIdx < 0) break;

            var endOfExe = exeIdx + 4;
            if (endOfExe == trimmed.Length || char.IsWhiteSpace(trimmed[endOfExe]))
            {
                return Environment.ExpandEnvironmentVariables(trimmed[..endOfExe]);
            }
            searchPos = endOfExe;
        }

        var firstSpace = trimmed.IndexOf(' ');
        var candidate = firstSpace > 0 ? trimmed[..firstSpace] : trimmed;
        return Environment.ExpandEnvironmentVariables(candidate);
    }

    [RelayCommand]
    private async Task ToggleStartupAsync(StartupItemViewModel? item)
    {
        if (item is null || item.IsUpdating) return;
        item.IsUpdating = true;
        try
        {
            var (ok, msg) = await _toolbox.SetStartupEntryEnabledAsync(item.Info, item.IsEnabled);
            if (!ok) item.IsEnabled = !item.IsEnabled;
            _showSnackbar(msg, null, null);
        }
        catch (Exception ex)
        {
            item.IsEnabled = !item.IsEnabled;
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            item.IsUpdating = false;
        }
    }

    [RelayCommand]
    public async Task LoadAppXAsync()
    {
        if (_isLoadingAppX) return;
        _isLoadingAppX = true;
        try
        {
            var list = await _toolbox.GetInstalledAppXAsync();
            AppXPackages.Clear();
            foreach (var item in list) AppXPackages.Add(new SelectableAppXViewModel(item));
            ApplyAppXFilter();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingAppX = false;
        }
    }

    [RelayCommand]
    private async Task RemoveSelectedAppXAsync()
    {
        if (IsBusy) return;
        var selected = AppXPackages.Where(a => a.IsSelected && !a.IsCritical).ToList();
        if (selected.Count == 0)
        {
            _showSnackbar(L("Выберите хотя бы одно некритичное приложение для удаления.", "Select at least one non-critical app to remove."), null, null);
            return;
        }

        IsBusy = true;
        try
        {
            var removed = 0;
            foreach (var app in selected)
            {
                var (ok, msg) = await _toolbox.RemoveAppXAsync(app.PackageFullName);
                if (ok)
                {
                    removed++;
                    AppXPackages.Remove(app);
                }
                else
                {
                    AppendConsole(L($"[Ошибка] {app.Name}: {msg}", $"[Error] {app.Name}: {msg}"));
                }
            }
            ApplyAppXFilter();
            _showSnackbar(L($"Удалено приложений: {removed} из {selected.Count}.", $"Removed apps: {removed} of {selected.Count}."), null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadDnsAsync()
    {
        if (_isLoadingDns) return;
        _isLoadingDns = true;
        try
        {
            await RefreshDnsCoreAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingDns = false;
        }
    }

    private async Task RefreshDnsCoreAsync()
    {
        var previousAlias = SelectedAdapter?.InterfaceAlias;
        var adapters = await _toolbox.GetAdaptersDnsAsync();
        Adapters.Clear();
        foreach (var a in adapters) Adapters.Add(a);
        SelectedAdapter = !string.IsNullOrWhiteSpace(previousAlias)
            ? Adapters.FirstOrDefault(a => string.Equals(a.InterfaceAlias, previousAlias, StringComparison.OrdinalIgnoreCase))
                ?? Adapters.FirstOrDefault()
            : Adapters.FirstOrDefault();
    }

    [RelayCommand]
    private async Task BenchmarkDnsAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var results = await _toolbox.BenchmarkDnsAsync(ToolboxCatalog.GetDnsProviders());
            foreach (var res in results)
            {
                var vm = DnsProviders.FirstOrDefault(d => d.Provider.Id == res.Provider.Id);
                if (vm is not null)
                {
                    vm.LatencyLabel = res.Reachable && res.LatencyMs.HasValue
                        ? $"{res.LatencyMs.Value} ms"
                        : L("Недоступен", "Unreachable");
                }
            }
            _showSnackbar(L("Бенчмарк DNS завершён.", "DNS benchmark complete."), null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ApplyDnsAsync(DnsItemViewModel? item)
    {
        if (IsBusy) return;
        if (item is null || SelectedAdapter is null)
        {
            _showSnackbar(L("Сначала выберите активный сетевой адаптер.", "Select an active network adapter first."), null, null);
            return;
        }

        IsBusy = true;
        try
        {
            var (ok, msg) = await _toolbox.SetAdapterDnsAsync(SelectedAdapter.InterfaceAlias, item.Provider);
            _showSnackbar(msg, null, null);
            if (ok) await RefreshDnsCoreAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ResetDnsToDhcpAsync()
    {
        if (SelectedAdapter is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _toolbox.SetAdapterDnsAsync(SelectedAdapter.InterfaceAlias, null);
            _showSnackbar(msg, null, null);
            if (ok) await RefreshDnsCoreAsync();
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    public async Task LoadFeaturesAsync()
    {
        if (_isLoadingFeatures) return;
        _isLoadingFeatures = true;
        try
        {
            var updated = await _toolbox.QueryOptionalFeaturesAsync(ToolboxCatalog.GetOptionalFeatures(AppLocalization.CurrentLanguage));
            OptionalFeatures.Clear();
            foreach (var f in updated) OptionalFeatures.Add(new FeatureItemViewModel(f));
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingFeatures = false;
        }
    }

    [RelayCommand]
    private async Task ToggleFeatureAsync(FeatureItemViewModel? feature)
    {
        if (feature is null || !feature.CanToggle) return;
        if (IsBusy)
        {
            feature.RefreshIsEnabledBinding();
            _showSnackbar(L("Дождитесь завершения текущей операции.", "Wait for the current operation to finish."), null, null);
            return;
        }
        var targetState = !feature.IsEnabled;
        feature.IsUpdating = true;
        IsBusy = true;
        try
        {
            AppendConsole($"> {(targetState ? L("Включение", "Enabling") : L("Отключение", "Disabling"))} {feature.FeatureName}...");
            var (ok, msg) = await _toolbox.SetOptionalFeatureAsync(
                feature.FeatureName,
                targetState,
                line => AppendConsole(line.Text));
            if (ok)
            {
                feature.IsEnabled = targetState;
            }
            else
            {
                feature.RefreshIsEnabledBinding();
            }
            _showSnackbar(msg, null, null);
        }
        catch (OperationCanceledException)
        {
            feature.RefreshIsEnabledBinding();
        }
        catch (Exception ex)
        {
            feature.RefreshIsEnabledBinding();
            ReportCommandError(ex);
        }
        finally
        {
            feature.IsUpdating = false;
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task InstallWingetAppAsync(WingetAppInfo? app) =>
        ExecuteWingetPackageAsync(app, isInstall: true);

    [RelayCommand]
    public async Task RefreshInstalledWingetAsync()
    {
        if (_isLoadingWinget) return;
        _isLoadingWinget = true;
        try
        {
            await RefreshWingetStateCoreAsync(showToast: true);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            _isLoadingWinget = false;
        }
    }

    private async Task RefreshWingetStateCoreAsync(bool showToast)
    {
        _installedWingetIds = await _toolbox.GetInstalledWingetIdsAsync();
        RefreshWingetCatalogOnly();
        UpdateOnlineInstalledFlags();
        if (showToast)
        {
            _showSnackbar(L($"Проверено установленных Winget-пакетов: {_installedWingetIds.Count}.", $"Detected {_installedWingetIds.Count} installed Winget packages."), null, null);
        }
    }

    private bool _isLoadingWinget;

    [RelayCommand]
    private async Task SearchWingetOnlineAsync()
    {
        var query = WingetOnlineQuery.Trim();
        if (string.IsNullOrWhiteSpace(query) || IsBusy) return;

        IsBusy = true;
        try
        {
            AppendConsole($"> winget search \"{query}\" --count 25");
            var found = await _toolbox.SearchWingetAsync(query, _installedWingetIds);
            OnlineWingetResults.Clear();
            foreach (var item in found) OnlineWingetResults.Add(item);
            HasOnlineWingetResults = OnlineWingetResults.Count > 0;
            if (!HasOnlineWingetResults)
            {
                _showSnackbar(L($"Ничего не найдено в Winget по запросу «{query}».", $"No Winget packages found for \"{query}\"."), null, null);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ClearOnlineWinget()
    {
        OnlineWingetResults.Clear();
        HasOnlineWingetResults = false;
        WingetOnlineQuery = string.Empty;
    }

    private async Task ExecuteWingetPackageAsync(WingetAppInfo? app, bool isInstall)
    {
        if (app is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var verb = isInstall ? "install" : "uninstall";
            AppendConsole($"> winget {verb} --id {app.Id} -e --silent");
            var (code, stdout, stderr) = await _toolbox.RunWingetPackageActionAsync(
                verb,
                app.Id,
                onOutput: line => AppendConsole(line.Text));
            if (code == 0)
            {
                if (isInstall) _installedWingetIds.Add(app.Id);
                else _installedWingetIds.Remove(app.Id);
                RefreshWingetCatalogOnly();
                UpdateOnlineInstalledFlags();
            }
            var errDetail = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
            var msg = code == 0
                ? (isInstall
                    ? L($"{app.Name} установлен/обновлён.", $"{app.Name} installed/updated.")
                    : L($"{app.Name} удалён через Winget.", $"{app.Name} uninstalled via Winget."))
                : (isInstall
                    ? L($"Ошибка установки {app.Name}: {errDetail}", $"Failed to install {app.Name}: {errDetail}")
                    : L($"Ошибка удаления {app.Name}: {errDetail}", $"Failed to uninstall {app.Name}: {errDetail}"));
            _showSnackbar(msg, null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task UninstallWingetAppAsync(WingetAppInfo? app) =>
        ExecuteWingetPackageAsync(app, isInstall: false);

    [RelayCommand]
    private async Task ExportWingetBundleAsync()
    {
        if (IsBusy) return;
        var path = _fileDialogs?.PickSaveJsonPath($"apritweaker-winget-{DateTime.Now:yyyyMMdd}.json");
        if (string.IsNullOrWhiteSpace(path)) return;

        IsBusy = true;
        try
        {
            var (code, stdout, stderr) = await _toolbox.ExportWingetPackagesAsync(
                path,
                onOutput: line => AppendConsole(line.Text));
            var errDetail = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
            _showSnackbar(
                code == 0
                    ? L($"Список программ экспортирован в {System.IO.Path.GetFileName(path)}.", $"Exported installed software list to {System.IO.Path.GetFileName(path)}.")
                    : L($"Ошибка экспорта Winget: {errDetail}", $"Winget export error: {errDetail}"),
                null,
                null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ImportWingetBundleAsync()
    {
        if (IsBusy) return;
        var path = _fileDialogs?.PickOpenJsonPath();
        if (string.IsNullOrWhiteSpace(path)) return;

        IsBusy = true;
        try
        {
            var (code, stdout, stderr) = await _toolbox.ImportWingetPackagesAsync(
                path,
                onOutput: line => AppendConsole(line.Text));
            if (code == 0) await RefreshWingetStateCoreAsync(showToast: false);
            var errDetail = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
            _showSnackbar(
                code == 0
                    ? L("Пакеты из списка Winget успешно установлены.", "Imported Winget bundle installed successfully.")
                    : L($"Ошибка импорта Winget: {errDetail}", $"Winget import error: {errDetail}"),
                null,
                null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RunDeepDebloatOperationAsync(
        string consoleBanner,
        Func<Action<CommandOutputLine>?, CancellationToken, Task<(bool Success, string Message)>> action,
        string successMessage)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            AppendConsole(consoleBanner);
            var (ok, msg) = await action(line => AppendConsole(line.Text), CancellationToken.None);
            _showSnackbar(ok ? successMessage : msg, null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task UninstallOneDriveAsync() => RunDeepDebloatOperationAsync(
        L("> Полное удаление и блокировка OneDrive...", "> Uninstalling and blocking OneDrive..."),
        (onOut, ct) => _toolbox.UninstallOneDriveAsync(onOut, ct),
        L("OneDrive полностью удалён и заблокирован.", "OneDrive uninstalled and blocked cleanly."));

    [RelayCommand]
    private Task RestoreOneDriveAsync() => RunDeepDebloatOperationAsync(
        L("> Восстановление OneDrive...", "> Restoring OneDrive..."),
        (onOut, ct) => _toolbox.RestoreOneDriveAsync(onOut, ct),
        L("OneDrive разблокирован и восстановлен.", "OneDrive unblocked and restored."));

    [RelayCommand]
    private Task DisableEdgeBloatAsync() => RunDeepDebloatOperationAsync(
        L("> Отключение EdgeUpdate, фоновой работы и рекламы Edge...", "> Suppressing EdgeUpdate and Edge background bloat..."),
        (onOut, ct) => _toolbox.DisableEdgeBloatAsync(onOut, ct),
        L("Фоновые службы, EdgeUpdate и рекламные политики Edge отключены.", "Edge background bloat and updater services disabled."));

    [RelayCommand]
    private Task RestoreEdgeDefaultsAsync() => RunDeepDebloatOperationAsync(
        L("> Восстановление стандартных служб и политик Edge...", "> Restoring Microsoft Edge default services and policies..."),
        (onOut, ct) => _toolbox.RestoreEdgeDefaultsAsync(onOut, ct),
        L("Стандартные службы и политики Microsoft Edge восстановлены.", "Microsoft Edge default services and policies restored."));

    private void UpdateOnlineInstalledFlags()
    {
        for (var i = 0; i < OnlineWingetResults.Count; i++)
        {
            var cur = OnlineWingetResults[i];
            OnlineWingetResults[i] = cur with { IsInstalled = _installedWingetIds.Contains(cur.Id) };
        }
    }

    [RelayCommand]
    private Task RunSfcScanAsync() => RunConsoleToolAsync("SFC /scannow", "sfc /scannow", usePowerShell: false);

    [RelayCommand]
    private Task RunDismRestoreAsync() => RunConsoleToolAsync(
        "DISM RestoreHealth",
        "DISM /Online /Cleanup-Image /RestoreHealth",
        usePowerShell: false);

    [RelayCommand]
    private Task FlushNetworkAsync() => RunConsoleToolAsync(
        L("Сброс DNS-кэша и Winsock", "Flush DNS Cache & Reset Winsock"),
        "ipconfig /flushdns && netsh winsock reset",
        usePowerShell: false);

    [RelayCommand]
    private Task CleanTempFilesAsync() => RunConsoleToolAsync(
        L("Очистка временных файлов (%TEMP%)", "Clean User Temp Files (%TEMP%)"),
        "if (-not [string]::IsNullOrWhiteSpace($env:TEMP) -and (Test-Path -LiteralPath $env:TEMP)) { Get-ChildItem -LiteralPath $env:TEMP -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue }; Write-Output 'User temp files cleaned.'",
        usePowerShell: true);

    [RelayCommand]
    private async Task CreateRestorePointAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            AppendConsole(L("> Создание точки восстановления Windows...", "> Creating Windows System Restore Point..."));
            var (ok, msg) = await _restorePoints.CreateRestorePointAsync($"ApriTweaker {DateTime.Now:yyyy-MM-dd HH:mm}");
            AppendConsole(msg);
            if (_onRestorePointCreated is not null)
            {
                await _onRestorePointCreated();
            }
            _showSnackbar(msg, null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RestartExplorerAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await ExplorerHelper.RestartExplorerAsync();
            _showSnackbar(L("Проводник Windows перезапущен.", "Windows Explorer restarted."), null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task CleanWindowsUpdateCacheAsync() => RunConsoleToolAsync(
        L("Очистка кэша Windows Update", "Clean Windows Update Cache"),
        "Stop-Service wuauserv, bits -Force -ErrorAction SilentlyContinue; if (-not [string]::IsNullOrWhiteSpace($env:windir)) { $dl = Join-Path $env:windir 'SoftwareDistribution\\Download'; if (Test-Path -LiteralPath $dl) { Get-ChildItem -LiteralPath $dl -Force -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue } }; Start-Service wuauserv, bits -ErrorAction SilentlyContinue; Write-Output 'Windows Update cache cleaned.'",
        usePowerShell: true);

    [RelayCommand]
    private async Task GenerateBatteryReportAsync()
    {
        if (IsBusy) return;
        var root = AppDataPaths.GetRootDirectory();
        var reportPath = System.IO.Path.Combine(root, "battery-report.html");
        if (reportPath.Contains('"'))
        {
            _showSnackbar(L("Некорректный путь к папке отчёта.", "Invalid report output path."), null, null);
            return;
        }

        try
        {
            System.IO.Directory.CreateDirectory(root);
        }
        catch (Exception ex)
        {
            _showSnackbar(L($"Не удалось создать папку отчёта: {ex.Message}", $"Failed to create report directory: {ex.Message}"), null, null);
            return;
        }
        var powercfg = SystemExecutablePaths.System32("powercfg.exe");
        await RunConsoleToolAsync(
            L("Отчёт о состоянии батареи", "Battery Health Report"),
            $"\"{powercfg}\" /batteryreport /output \"{reportPath}\"",
            usePowerShell: false);
        if (System.IO.File.Exists(reportPath))
        {
            try
            {
                using var _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(reportPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _showSnackbar(L($"Отчёт сохранён ({reportPath}), но не удалось открыть: {ex.Message}", $"Report saved ({reportPath}), failed to open: {ex.Message}"), null, null);
            }
        }
    }

    [RelayCommand]
    private Task UpgradeAllWingetAsync() => RunConsoleToolAsync(
        L("Обновление всех программ через Winget", "Upgrade All Software via Winget"),
        "winget upgrade --all --accept-package-agreements --accept-source-agreements",
        usePowerShell: false);

    [RelayCommand]
    private Task ApplyPowerTuningAsync(string? preset) => preset switch
    {
        "CoreParkingOff" => RunConsoleToolAsync(
            L("Отключение парковки ядер CPU (AC 100%)", "Disable CPU Core Parking (AC 100%)"),
            "powercfg -setacvalueindex scheme_current sub_processor CPMINCORES 100 && powercfg /setactive scheme_current",
            usePowerShell: false),
        "CoreParkingDefault" => RunConsoleToolAsync(
            L("Стандартная парковка ядер CPU (AC 5%)", "Restore Default CPU Core Parking (AC 5%)"),
            "powercfg -setacvalueindex scheme_current sub_processor CPMINCORES 5 && powercfg /setactive scheme_current",
            usePowerShell: false),
        "UsbSuspendOff" => RunConsoleToolAsync(
            L("Отключение энергосбережения USB (AC)", "Disable USB Selective Suspend (AC)"),
            "powercfg -setacvalueindex scheme_current 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0 && powercfg /setactive scheme_current",
            usePowerShell: false),
        "UsbSuspendDefault" => RunConsoleToolAsync(
            L("Стандартное энергосбережение USB (AC)", "Restore Default USB Selective Suspend (AC)"),
            "powercfg -setacvalueindex scheme_current 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1 && powercfg /setactive scheme_current",
            usePowerShell: false),
        _ => Task.CompletedTask
    };

    [RelayCommand]
    private void LaunchSystemTool(string? toolExecutable)
    {
        if (string.IsNullOrWhiteSpace(toolExecutable)) return;
        try
        {
            using var _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(toolExecutable) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _showSnackbar(L($"Не удалось открыть {toolExecutable}: {ex.Message}", $"Failed to open {toolExecutable}: {ex.Message}"), null, null);
        }
    }

    [RelayCommand]
    private void SelectBloatAppX()
    {
        var bloatHints = new[]
        {
            "Clipchamp", "Bing", "Solitaire", "Copilot", "GetHelp", "Getstarted",
            "FeedbackHub", "People", "YourPhone", "Zune", "Teams", "Todos",
            "News", "Weather", "StickyNotes", "MixedReality", "OfficeHub", "PowerAutomate"
        };

        var count = 0;
        foreach (var app in FilteredAppXPackages)
        {
            if (app.IsCritical) continue;
            if (bloatHints.Any(h => app.Name.Contains(h, StringComparison.OrdinalIgnoreCase)))
            {
                app.IsSelected = true;
                count++;
            }
        }
        _showSnackbar(L($"Отмечено bloat-приложений: {count}.", $"Selected bloatware apps: {count}."), null, null);
    }

    [RelayCommand]
    private void ClearAppXSelection()
    {
        foreach (var app in AppXPackages) app.IsSelected = false;
    }

    private async Task RunConsoleToolAsync(string label, string command, bool usePowerShell)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            AppendConsole(L($"> Запуск: {label}...", $"> Running: {label}..."));
            var (code, _, _) = await _toolbox.RunRepairCommandAsync(command, usePowerShell, line => AppendConsole(line.Text));
            AppendConsole(L($"[Завершено, код выхода: {code}]", $"[Finished, exit code: {code}]"));
            _showSnackbar(L($"{label}: завершено (код {code}).", $"{label}: completed (exit code {code})."), null, null);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            ReportCommandError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyAppXFilter()
    {
        FilteredAppXPackages.Clear();
        foreach (var item in AppXPackages)
        {
            if (HideCriticalAppX && item.IsCritical) continue;
            if (!string.IsNullOrWhiteSpace(AppXSearch)
                && !item.Name.Contains(AppXSearch, StringComparison.OrdinalIgnoreCase)
                && !item.Category.Contains(AppXSearch, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            FilteredAppXPackages.Add(item);
        }
    }

    private void AppendConsole(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        string? syncSnapshot = null;
        lock (_consoleBuffer)
        {
            _consoleBuffer.AppendLine(text);
            if (_consoleBuffer.Length > 24000)
            {
                _consoleBuffer.Remove(0, _consoleBuffer.Length - 20000);
            }
            if (System.Windows.Application.Current?.Dispatcher is null)
            {
                syncSnapshot = _consoleBuffer.ToString();
            }
        }
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is not null)
        {
            dispatcher.InvokeAsync(() =>
            {
                string latest;
                lock (_consoleBuffer)
                {
                    latest = _consoleBuffer.ToString();
                }
                ConsoleOutput = latest;
            });
        }
        else if (syncSnapshot is not null)
        {
            ConsoleOutput = syncSnapshot;
        }
    }
}
