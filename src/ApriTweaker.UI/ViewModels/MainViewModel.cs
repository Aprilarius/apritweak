using System.Collections.ObjectModel;
using System.Globalization;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Operations;
using ApriTweaker.Engine.Registry;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public enum NavSection
{
    Dashboard,
    Tweaks,
    Debloat,
    NetworkDns,
    Toolbox,
    Backups,
    DefenderSettings,
    WindowsUpdate,
    Themes,
    FlbTweaks,
    SystemInfo,
    Appearance
}

public enum StateFilterMode
{
    All,
    AppliedOnly,
    DefaultOnly,
    CustomOnly
}

public enum TweakSortMode
{
    Default,
    AppliedFirst,
    SafeFirst,
    Alphabetical
}

public sealed partial class CategorySummaryItem : ObservableObject
{
    public TweakCategory Category { get; }
    public string Title { get; }
    public int TotalCount { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CounterText))]
    [NotifyPropertyChangedFor(nameof(ProgressPercent))]
    private int _appliedCount;

    public string CounterText => $"{AppliedCount} / {TotalCount}";
    public double ProgressPercent => TotalCount > 0 ? Math.Round(AppliedCount * 100.0 / TotalCount, 1) : 0;

    public CategorySummaryItem(TweakCategory category, string title, int totalCount)
    {
        Category = category;
        Title = title;
        TotalCount = totalCount;
    }
}

public sealed partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly ITweakEngine _engine;
    private readonly ISystemDiagnosticsService _diagnostics;
    private readonly IRestorePointService _restorePoints;
    private readonly IFileDialogService _fileDialogs;
    private readonly JsonFavoritesStore _favoritesStore;
    private readonly IComponentRestartService _componentRestart;
    private readonly IDesiredStateStore? _desiredState;
    private readonly IDisposable? _ownedThemeService;
    private IReadOnlyList<TweakDefinition> _catalog;
    private CancellationTokenSource? _snackbarCts;
    private CancellationTokenSource? _scanCts;
    private bool _isDisposed;
    private Action? _snackbarActionCallback;
    private List<TweakItemViewModel> _pendingPresetTweaks = [];
    private Dictionary<string, string>? _pendingProfileChoices;
    private TweakItemViewModel? _pendingRiskItem;
    private object? _pendingRiskChoiceValue;
    private bool _isRevertPreviewMode;
    private bool _isRevertAllBackupsMode;
    private bool _suppressFilter;

    public ObservableCollection<TweakItemViewModel> AllTweakItems { get; } = [];
    public BulkObservableCollection<TweakItemViewModel> FilteredTweakItems { get; } = [];
    public ObservableCollection<TweakItemViewModel> DriftedTweakItems { get; } = [];
    public ObservableCollection<TweakPreset> Presets { get; } = [];
    public ObservableCollection<CategorySummaryItem> CategorySummaries { get; } = [];

    public ToolboxViewModel Toolbox { get; }
    public BackupsHistoryViewModel BackupsHistory { get; }
    public DefenderSettingsViewModel DefenderSettings { get; }
    public WindowsUpdateViewModel WindowsUpdate { get; }
    public WindowsThemesViewModel WindowsThemes { get; }
    public FlbTweaksViewModel FlbTweaks { get; }
    public SystemInfoViewModel HardwareInfo { get; }
    public AppearanceViewModel Appearance { get; }

    [ObservableProperty]
    private NavSection _activeSection = NavSection.Dashboard;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    private TweakCategory? _selectedCategory;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    private TweakRiskLevel? _selectedRiskFilter;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    private StateFilterMode _stateFilter = StateFilterMode.All;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    private TweakSortMode _sortMode = TweakSortMode.Default;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    private bool _onlyFavorites;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasActiveFilters))]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private SystemSnapshot _systemInfo = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AppliedPercent))]
    private int _appliedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AppliedPercent))]
    private int _totalCount;

    public bool HasActiveFilters =>
        SelectedCategory.HasValue
        || SelectedRiskFilter.HasValue
        || StateFilter != StateFilterMode.All
        || SortMode != TweakSortMode.Default
        || OnlyFavorites
        || !string.IsNullOrWhiteSpace(SearchQuery);

    public double AppliedPercent => TotalCount > 0 ? Math.Round(AppliedCount * 100.0 / TotalCount, 1) : 0;
    public string AppVersionLabel => $"v{AppearanceViewModel.CurrentAppVersion}";
    public string LanguageShortCode => string.Equals(Appearance.SelectedLanguage, "en", StringComparison.OrdinalIgnoreCase) ? "EN" : "RU";

    [ObservableProperty]
    private bool _isScanning;

    [ObservableProperty]
    private bool _isBatchRunning;

    [ObservableProperty]
    private string _batchStatusText = string.Empty;

    [ObservableProperty]
    private bool _isSnackbarVisible;

    [ObservableProperty]
    private string _snackbarMessage = string.Empty;

    [ObservableProperty]
    private string? _snackbarActionLabel;

    [ObservableProperty]
    private bool _isPresetPreviewOpen;

    [ObservableProperty]
    private string _presetPreviewTitle = string.Empty;

    [ObservableProperty]
    private string _presetPreviewDescription = string.Empty;

    [ObservableProperty]
    private string _presetPreviewConfirmLabel = AppLocalization.Pick("Применить пресет", "Apply Preset");

    [ObservableProperty]
    private bool _canConfirmPresetPreview = true;

    [ObservableProperty]
    private bool _needsRestart;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDriftedTweaks))]
    private int _driftedCount;

    public bool HasDriftedTweaks => DriftedCount > 0;

    [ObservableProperty]
    private bool _hasHighRiskPreviewItems;

    [ObservableProperty]
    private bool _isRiskConfirmOpen;

    [ObservableProperty]
    private string _riskConfirmTitle = string.Empty;

    [ObservableProperty]
    private string _riskConfirmDescription = string.Empty;

    [ObservableProperty]
    private string _riskConfirmDetails = string.Empty;

    [ObservableProperty]
    private bool _isRiskConfirmExpert;

    [ObservableProperty]
    private bool _useTrustedInstallerForRisk;

    public ObservableCollection<TweakItemViewModel> PresetPreviewItems { get; } = [];

    public bool IsElevated => SystemInfo.IsElevated;
    public bool IsPortableMode => AppDataPaths.IsPortable;
    public bool IsSystemRestoreAvailable => SystemInfo.SystemRestoreAvailable;

    public MainViewModel(
        ITweakEngine engine,
        ISystemDiagnosticsService diagnostics,
        IRestorePointService restorePoints,
        IBackupStore backupStore,
        IAuditLogger auditLogger,
        IProfileService profileService,
        IFileDialogService fileDialogs,
        ToolboxServices toolboxServices,
        M3ThemeService themeService,
        SystemCleanerService? cleanerService = null,
        HostsFileService? hostsService = null,
        JsonFavoritesStore? favoritesStore = null,
        EnvironmentPathService? envPathService = null,
        IComponentRestartService? componentRestart = null,
        IDesiredStateStore? desiredState = null,
        IUpdateCheckService? updateChecker = null,
        IRegistryAccessor? registryAccessor = null,
        IServiceAccessor? serviceAccessor = null,
        ICommandRunner? commandRunner = null,
        INetworkInspectorService? networkInspector = null,
        IFirewallRuleService? firewallRules = null,
        IScheduledTaskInspectorService? taskInspector = null,
        IDriverStoreService? driverStore = null,
        ICrashDiagnosticsService? crashDiagnostics = null,
        IWindowsThemeService? windowsThemeService = null,
        ISystemInfoService? systemInfoService = null)
    {
        _engine = engine;
        _diagnostics = diagnostics;
        _restorePoints = restorePoints;
        _fileDialogs = fileDialogs;
        _favoritesStore = favoritesStore ?? new JsonFavoritesStore();
        _componentRestart = componentRestart ?? new NoOpComponentRestartService();
        _desiredState = desiredState;
        var customDir = System.IO.Path.Combine(AppDataPaths.GetRootDirectory(), "CustomTweaks");
        _catalog = TweakCatalog.GetAll(customDir);
        TotalCount = _catalog.Count;

        var favIds = _favoritesStore.LoadFavoriteIds();
        foreach (var def in _catalog)
        {
            var item = new TweakItemViewModel(def, HandleToggleTweakAsync, HandleRevertTweakAsync, OnTweakFavoriteChanged, HandleChoiceTweakAsync)
            {
                IsFavorite = favIds.Contains(def.Id)
            };
            AllTweakItems.Add(item);
        }

        ReloadLocalizedPresets();

        BackupsHistory = new BackupsHistoryViewModel(
            backupStore,
            auditLogger,
            engine,
            profileService,
            fileDialogs,
            () => _catalog,
            () => RefreshAllStatesAsync(),
            ShowSnackbar,
            _componentRestart,
            () => NeedsRestart = true);
        Toolbox = new ToolboxViewModel(
            toolboxServices,
            restorePoints,
            ShowSnackbar,
            cleanerService,
            hostsService,
            envPathService,
            fileDialogs,
            () => BackupsHistory.LoadAsync(),
            networkInspector,
            firewallRules,
            taskInspector,
            driverStore,
            crashDiagnostics);
        DefenderSettings = new DefenderSettingsViewModel(fileDialogs, ShowSnackbar);
        var wuReg = registryAccessor ?? new WindowsRegistryAccessor();
        WindowsUpdate = new WindowsUpdateViewModel(
            wuReg,
            serviceAccessor ?? new ServiceAccessor(wuReg),
            commandRunner ?? new ProcessCommandRunner(),
            ShowSnackbar);
        if (windowsThemeService is null)
        {
            var owned = new WindowsThemeService(wuReg);
            _ownedThemeService = owned;
            windowsThemeService = owned;
        }
        WindowsThemes = new WindowsThemesViewModel(
            windowsThemeService,
            restorePoints,
            fileDialogs,
            ShowSnackbar);
        FlbTweaks = new FlbTweaksViewModel(
            engine,
            _componentRestart,
            ShowSnackbar,
            () => NeedsRestart = true);
        var resolvedCmd = commandRunner ?? new ProcessCommandRunner();
        HardwareInfo = new SystemInfoViewModel(
            systemInfoService ?? new SystemInfoService(new BatteryHealthService(resolvedCmd)),
            fileDialogs,
            ShowSnackbar);
        Appearance = new AppearanceViewModel(themeService, msg => ShowSnackbar(msg, null, null), updateChecker);

        InitCategorySummaries();
        ApplyFilter();
        AppLocalization.LanguageChanged += OnAppLanguageChanged;
    }

    private void OnAppLanguageChanged(string _)
    {
        if (_isDisposed) return;
        ReloadLocalizedPresets();
        Toolbox.RefreshLocalizedCatalog();
        DefenderSettings.RefreshLocalizedText();
        WindowsUpdate.RefreshLocalizedText();
        WindowsThemes.RefreshLocalizedText();
        FlbTweaks.RefreshLocalizedText();
        HardwareInfo.RefreshLocalizedText();
        CategorySummaries.Clear();
        InitCategorySummaries();
        UpdateCategorySummaries();
        foreach (var item in AllTweakItems)
        {
            item.NotifyStateRefreshed();
        }
        OnPropertyChanged(nameof(SystemInfo));
        OnPropertyChanged(nameof(LanguageShortCode));
        BackupsHistory.ApplyHistoryFilter();
        if (!IsPresetPreviewOpen)
        {
            PresetPreviewConfirmLabel = L("Применить пресет", "Apply Preset");
        }
        ApplyFilter();
    }

    private static void CancelSafe(CancellationTokenSource? cts)
    {
        if (cts is null) return;
        try { cts.Cancel(); }
        catch (ObjectDisposedException) { }
    }

    public void Cleanup()
    {
        if (_isDisposed) return;
        _isDisposed = true;
        AppLocalization.LanguageChanged -= OnAppLanguageChanged;

        CancelSafe(Interlocked.Exchange(ref _snackbarCts, null));
        CancelSafe(Interlocked.Exchange(ref _scanCts, null));
        Toolbox.Cleanup();
        HardwareInfo.Cleanup();
        _ownedThemeService?.Dispose();
    }

    public void Dispose() => Cleanup();

    private void ReloadLocalizedPresets()
    {
        Presets.Clear();
        foreach (var preset in TweakCatalog.GetPresets(AppLocalization.CurrentLanguage))
        {
            Presets.Add(preset);
        }
    }

    private static string L(string ru, string en) => AppLocalization.Pick(ru, en);

    private void RunSafeFireAndForget(Task task, string contextLabel)
    {
        _ = ObserveTaskAsync(task, contextLabel);
    }

    private async Task ObserveTaskAsync(Task task, string contextLabel)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
            // Ignore cancellation on view navigation/rescan.
        }
        catch (Exception ex)
        {
            ShowSnackbar($"{contextLabel}: {ex.Message}", null, null);
        }
    }

    partial void OnSearchQueryChanged(string value)
    {
        if (_suppressFilter) return;
        if (!string.IsNullOrWhiteSpace(value) && ActiveSection != NavSection.Tweaks)
        {
            _suppressFilter = true;
            try
            {
                ActiveSection = NavSection.Tweaks;
                SelectedCategory = null;
            }
            finally
            {
                _suppressFilter = false;
            }
        }
        ApplyFilter();
    }

    partial void OnSelectedCategoryChanged(TweakCategory? value) { if (!_suppressFilter) ApplyFilter(); }
    partial void OnSelectedRiskFilterChanged(TweakRiskLevel? value) { if (!_suppressFilter) ApplyFilter(); }
    partial void OnStateFilterChanged(StateFilterMode value) { if (!_suppressFilter) ApplyFilter(); }
    partial void OnSortModeChanged(TweakSortMode value) { if (!_suppressFilter) ApplyFilter(); }
    partial void OnOnlyFavoritesChanged(bool value) { if (!_suppressFilter) ApplyFilter(); }

    private void OnTweakFavoriteChanged(TweakItemViewModel _)
    {
        _favoritesStore.SaveFavoriteIds(AllTweakItems.Where(t => t.IsFavorite).Select(t => t.Id));
        if (OnlyFavorites) ApplyFilter();
    }

    public async Task InitializeAsync()
    {
        try
        {
            SystemInfo = await _diagnostics.GetSnapshotAsync();
            OnPropertyChanged(nameof(IsElevated));
            OnPropertyChanged(nameof(IsSystemRestoreAvailable));
            await RefreshAllStatesAsync();
            await BackupsHistory.LoadAsync();
            await Toolbox.LoadDnsAsync();
            if (AppDataPaths.PortableFallbackOccurred)
            {
                ShowSnackbar(
                    L("Папка приложения защищена от записи: данные сохраняются в %LocalAppData%\\ApriTweaker.",
                      "Application folder is read-only: falling back to %LocalAppData%\\ApriTweaker."),
                    null,
                    null);
            }
        }
        catch (Exception ex)
        {
            ShowSnackbar(L($"Ошибка инициализации: {ex.Message}", $"Initialization error: {ex.Message}"), null, null);
        }
    }

    [RelayCommand]
    public async Task RefreshAllStatesAsync()
    {
        await RefreshStatesInternalAsync(cancelInFlight: false);
    }

    private async Task RefreshStatesInternalAsync(bool cancelInFlight)
    {
        if (IsScanning && !cancelInFlight)
        {
            return;
        }

        using var cts = new CancellationTokenSource();
        CancelSafe(Interlocked.Exchange(ref _scanCts, cts));
        var ct = cts.Token;

        IsScanning = true;
        try
        {
            var itemsSnapshot = AllTweakItems.ToList();
            var catalogSnapshot = _catalog;
            var snapshots = await _engine.DetectAllAsync(catalogSnapshot, ct);
            ct.ThrowIfCancellationRequested();

            var applied = 0;
            foreach (var item in itemsSnapshot)
            {
                ct.ThrowIfCancellationRequested();
                if (snapshots.TryGetValue(item.Id, out var snap))
                {
                    item.State = snap.State;
                    item.StatusMessage = snap.ErrorMessage;
                    if (snap.State == TweakState.Applied) applied++;
                }
                if (item.HasChoices && item.IsSupported)
                {
                    var curVal = await _engine.ReadPrimaryValueAsync(item.Definition, ct);
                    item.SyncSelectedChoice(curVal);
                }
            }
            if (ReferenceEquals(_scanCts, cts))
            {
                AppliedCount = applied;
                UpdateCategorySummaries();
                ApplyFilter();
                await RefreshDriftTrackingAsync();
            }
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer catalog reload or window close.
        }
        finally
        {
            if (Interlocked.CompareExchange(ref _scanCts, null, cts) == cts)
            {
                IsScanning = false;
            }
        }
    }

    public async Task RefreshDriftTrackingAsync()
    {
        if (_desiredState is null)
        {
            DriftedTweakItems.Clear();
            DriftedCount = 0;
            return;
        }

        var desiredIds = await _desiredState.GetDesiredIdsAsync();
        DriftedTweakItems.Clear();
        foreach (var item in AllTweakItems)
        {
            if (desiredIds.Contains(item.Id)
                && item.IsSupported
                && item.State is TweakState.Default or TweakState.Custom)
            {
                DriftedTweakItems.Add(item);
            }
        }
        DriftedCount = DriftedTweakItems.Count;
    }

    [RelayCommand]
    private void PreviewDriftedTweaks()
    {
        if (DriftedTweakItems.Count == 0) return;
        OpenBatchPreview(
            AppLocalization.Get("S_DriftPreviewTitle", "Восстановление сброшенных твиков"),
            AppLocalization.Get("S_DriftPreviewDesc", "Эти твики ранее были применены, но сбросились (например, после обновления Windows)."),
            AppLocalization.Get("S_DriftPreviewConfirm", "Восстановить всё"),
            DriftedTweakItems.ToList(),
            isRevertMode: false);
    }

    [RelayCommand]
    private async Task DismissDriftAsync()
    {
        if (_desiredState is null || DriftedTweakItems.Count == 0) return;
        foreach (var item in DriftedTweakItems.ToList())
        {
            await _desiredState.UnmarkAsync(item.Id);
        }
        await RefreshDriftTrackingAsync();
        ShowSnackbar(AppLocalization.Get("S_DriftDismissedMsg", "Напоминание о сброшенных твиках очищено."), null, null);
    }

    [RelayCommand]
    private async Task OpenAndReloadCustomTweaksAsync()
    {
        var dir = System.IO.Path.Combine(AppDataPaths.GetRootDirectory(), "CustomTweaks");
        await Task.Run(() => CustomTweakLoader.EnsureSampleTemplateExists(dir));
        try
        {
            using var _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true });
        }
        catch
        {
            // Ignore shell launch failures; reload still runs cleanly.
        }

        await ReloadCustomTweaksInternalAsync(dir);
    }

    private int _isReloadingCustomTweaks;

    public async Task ReloadCustomTweaksInternalAsync(string? directory = null)
    {
        if (Interlocked.CompareExchange(ref _isReloadingCustomTweaks, 1, 0) != 0)
        {
            return;
        }

        try
        {
            var (catalog, favIds) = await Task.Run(() =>
                (TweakCatalog.GetAll(directory), _favoritesStore.LoadFavoriteIds()));

            _catalog = catalog;
            TotalCount = _catalog.Count;

            AllTweakItems.Clear();
            foreach (var def in _catalog)
            {
                var item = new TweakItemViewModel(def, HandleToggleTweakAsync, HandleRevertTweakAsync, OnTweakFavoriteChanged, HandleChoiceTweakAsync)
                {
                    IsFavorite = favIds.Contains(def.Id)
                };
                AllTweakItems.Add(item);
            }

            CategorySummaries.Clear();
            InitCategorySummaries();
            await RefreshStatesInternalAsync(cancelInFlight: true);

            var customCount = _catalog.Count - TweakCatalog.GetBuiltIn().Count;
            var warnCount = TweakCatalog.CustomLoadWarnings.Count;
            var msg = warnCount > 0
                ? L($"Загружено своих твиков: {customCount} (предупреждений: {warnCount}).", $"Loaded {customCount} custom tweaks ({warnCount} warnings).")
                : L($"Каталог обновлён (своих твиков: {customCount}).", $"Catalog reloaded ({customCount} custom tweaks).");
            ShowSnackbar(msg, null, null);
        }
        finally
        {
            Volatile.Write(ref _isReloadingCustomTweaks, 0);
        }
    }

    public bool ShowDefenderSection => !ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild;

    [RelayCommand]
    private void Navigate(NavSection section)
    {
        if (ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild && section == NavSection.DefenderSettings)
        {
            return;
        }
        ActiveSection = section;
        if (section != NavSection.SystemInfo)
        {
            HardwareInfo.StopLiveMonitoring();
        }
        if (section == NavSection.Backups)
        {
            RunSafeFireAndForget(BackupsHistory.LoadAsync(), L("История", "History"));
        }
        else if (section == NavSection.Themes)
        {
            RunSafeFireAndForget(WindowsThemes.RefreshAllAsync(), L("Темы Windows", "Windows Themes"));
        }
        else if (section == NavSection.FlbTweaks)
        {
            RunSafeFireAndForget(FlbTweaks.RefreshStatesAsync(), "FLBTWEAKS");
        }
        else if (section == NavSection.SystemInfo && !HardwareInfo.HasReport)
        {
            RunSafeFireAndForget(HardwareInfo.RefreshAllAsync(), L("О системе", "System Info"));
        }
        else if (section == NavSection.Debloat)
        {
            if (Toolbox.ActiveDebloatTab == DebloatTab.AppX && Toolbox.AppXPackages.Count == 0)
                RunSafeFireAndForget(Toolbox.LoadAppXAsync(), "AppX");
            else if (Toolbox.ActiveDebloatTab == DebloatTab.Win32Programs && Toolbox.AllWin32Apps.Count == 0)
                RunSafeFireAndForget(Toolbox.LoadWin32AppsAsync(), "Win32");
        }
        else if (section == NavSection.Toolbox)
        {
            RunSafeFireAndForget(Toolbox.LoadPowerPlansAsync(), L("Схемы питания", "Power plans"));
            RunSafeFireAndForget(Toolbox.LoadFeaturesAsync(), L("Компоненты Windows", "Windows features"));
        }
        else if (section == NavSection.NetworkDns)
        {
            RunSafeFireAndForget(Toolbox.LoadDnsAsync(), "DNS");
        }
        else if (section == NavSection.WindowsUpdate)
        {
            RunSafeFireAndForget(WindowsUpdate.EnsureLoadedAsync(), "Windows Update");
        }
    }

    [RelayCommand]
    private void SelectCategory(TweakCategory? category)
    {
        SelectedCategory = category;
        ActiveSection = NavSection.Tweaks;
    }

    [RelayCommand]
    private void SetRiskFilter(TweakRiskLevel? risk) => SelectedRiskFilter = risk;

    [RelayCommand]
    private void SetStateFilter(StateFilterMode mode) => StateFilter = mode;

    [RelayCommand]
    private void SetSortMode(TweakSortMode mode) => SortMode = mode;

    [RelayCommand]
    private void ResetFilters()
    {
        _suppressFilter = true;
        try
        {
            SelectedCategory = null;
            SelectedRiskFilter = null;
            StateFilter = StateFilterMode.All;
            SortMode = TweakSortMode.Default;
            OnlyFavorites = false;
            SearchQuery = string.Empty;
        }
        finally
        {
            _suppressFilter = false;
        }
        ApplyFilter();
    }

    [RelayCommand]
    private void OpenAppliedTweaks()
    {
        _suppressFilter = true;
        try
        {
            SelectedCategory = null;
            SelectedRiskFilter = null;
            OnlyFavorites = false;
            SearchQuery = string.Empty;
            StateFilter = StateFilterMode.AppliedOnly;
            ActiveSection = NavSection.Tweaks;
        }
        finally
        {
            _suppressFilter = false;
        }
        ApplyFilter();
    }

    [RelayCommand]
    private void ToggleLanguage()
    {
        var next = string.Equals(Appearance.SelectedLanguage, "en", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";
        Appearance.SetLanguageCommand.Execute(next);
        OnPropertyChanged(nameof(LanguageShortCode));
    }

    [RelayCommand]
    private async Task ExportPowerShellScriptAsync()
    {
        await ExportPowerShellInternalAsync(isRollback: false);
    }

    [RelayCommand]
    private async Task ExportRollbackPowerShellScriptAsync()
    {
        await ExportPowerShellInternalAsync(isRollback: true);
    }

    private static TweakDefinition ResolveExportDefinition(TweakItemViewModel item)
    {
        if (item.HasChoices && item.SelectedChoice is { } selected)
        {
            var ops = item.Definition.Operations.ToList();
            var regIdx = ops.FindIndex(o => o is RegistryOperation);
            if (regIdx >= 0 && ops[regIdx] is RegistryOperation reg)
            {
                ops[regIdx] = reg with { AppliedValue = selected.Value };
                return item.Definition with { Operations = ops };
            }
        }
        return item.Definition;
    }

    private async Task ExportPowerShellInternalAsync(bool isRollback)
    {
        var applied = AllTweakItems
            .Where(t => t.IsApplied || (t.HasChoices && t.State == TweakState.Custom))
            .Select(ResolveExportDefinition)
            .ToList();
        if (applied.Count == 0)
        {
            ShowSnackbar(L("Нет применённых твиков для экспорта в скрипт.", "No applied tweaks to export as a script."), null, null);
            return;
        }

        var prefix = isRollback ? "apritweaker-rollback" : "apritweaker-apply";
        var path = _fileDialogs.PickSavePs1Path($"{prefix}-{DateTime.Now:yyyyMMdd}.ps1");
        if (string.IsNullOrWhiteSpace(path)) return;

        var script = BuildPowerShellScript(applied, isRollback);
        try
        {
            await System.IO.File.WriteAllTextAsync(path, script, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
            var msg = isRollback
                ? L($"Сохранён скрипт отката ({applied.Count} твиков).", $"Saved rollback script ({applied.Count} tweaks).")
                : L($"Сохранён PowerShell-скрипт ({applied.Count} твиков).", $"Saved PowerShell script ({applied.Count} tweaks).");
            ShowSnackbar(msg, null, null);
        }
        catch (Exception ex)
        {
            ShowSnackbar(L($"Ошибка сохранения скрипта: {ex.Message}", $"Failed to save script: {ex.Message}"), null, null);
        }
    }

    public static string BuildPowerShellScript(IEnumerable<TweakDefinition> tweaks, bool isRollback = false)
    {
        var list = tweaks.ToList();
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# ApriTweaker Standalone PowerShell Script");
        sb.AppendLine(isRollback ? "# Mode: Rollback / Restore Defaults" : "# Mode: Apply Tweaks");
        sb.AppendLine(System.Globalization.CultureInfo.InvariantCulture, $"# Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        if (list.Any(t => t.RequiresAdmin))
        {
            sb.AppendLine("#Requires -RunAsAdministrator");
        }
        else
        {
            sb.AppendLine("# User-scope tweaks only (HKCU).");
        }
        sb.AppendLine("$ErrorActionPreference = 'Continue'");
        sb.AppendLine();

        foreach (var tweak in list)
        {
            PowerShellHelper.AppendTweakOperations(sb, tweak, isRollback);
        }

        if (list.Any(t => t.RequiresExplorerRestart))
        {
            sb.AppendLine("Write-Host 'Restarting Windows Explorer to apply shell changes...'");
            sb.AppendLine("Stop-Process -Name explorer -Force -ErrorAction SilentlyContinue");
        }

        return sb.ToString();
    }

    private static string FormatRiskLabel(TweakRiskLevel risk) => risk switch
    {
        TweakRiskLevel.Safe => AppLocalization.Get("S_RiskSafe", L("Безопасно", "Safe")),
        TweakRiskLevel.Moderate => AppLocalization.Get("S_RiskModerate", L("Умеренно", "Moderate")),
        TweakRiskLevel.Advanced => AppLocalization.Get("S_RiskAdvanced", L("Продвинутый", "Advanced")),
        TweakRiskLevel.Expert => AppLocalization.Get("S_RiskExpert", L("Эксперт", "Expert")),
        _ => risk.ToString()
    };

    [RelayCommand]
    private async Task ExportHtmlReportAsync()
    {
        var reportsDir = System.IO.Path.Combine(AppDataPaths.GetRootDirectory(), "Reports");
        var now = DateTimeOffset.Now;
        var path = System.IO.Path.Combine(reportsDir, $"apritweaker-report-{now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.html");
        var langAttr = AppLocalization.CurrentLanguage == "en" ? "en" : "ru";

        var appliedRows = string.Join("\n", AllTweakItems
            .Where(t => t.IsApplied || (t.HasChoices && t.State == TweakState.Custom))
            .Select(t =>
            $"<tr><td>{System.Net.WebUtility.HtmlEncode(t.Title)}</td><td>{System.Net.WebUtility.HtmlEncode(t.Subcategory)}</td><td>{System.Net.WebUtility.HtmlEncode(FormatRiskLabel(t.RiskLevel))}</td><td><code>{System.Net.WebUtility.HtmlEncode(t.Id)}</code></td></tr>"));

        var dateStr = now.ToString("dd.MM.yyyy HH:mm:ss", CultureInfo.InvariantCulture);
        var availRam = SystemInfo.AvailableRamGb.ToString(CultureInfo.InvariantCulture);
        var totalRam = SystemInfo.TotalRamGb.ToString(CultureInfo.InvariantCulture);
        var html = $$"""
            <!DOCTYPE html>
            <html lang="{{langAttr}}">
            <head>
            <meta charset="utf-8" />
            <title>{{L("ApriTweaker — Отчёт о состоянии системы", "ApriTweaker — System State Report")}}</title>
            <style>
            body{font-family:'Segoe UI',sans-serif;background:#141218;color:#e6e0e9;margin:0;padding:32px;}
            .card{background:#1d1b20;border:1px solid #49454f;border-radius:16px;padding:20px;margin-bottom:20px;}
            h1{color:#d0bcff;margin-top:0;} h2{color:#ccc2dc;}
            table{width:100%;border-collapse:collapse;} th,td{text-align:left;padding:10px;border-bottom:1px solid #36343b;}
            th{color:#d0bcff;} code{background:#2b2930;padding:2px 6px;border-radius:6px;}
            </style>
            </head>
            <body>
            <div class="card">
              <h1>ApriTweaker — {{L("Отчёт о состоянии системы", "System State Report")}}</h1>
              <p><strong>{{L("Дата", "Date")}}:</strong> {{dateStr}}</p>
              <p><strong>{{L("ОС", "OS")}}:</strong> {{System.Net.WebUtility.HtmlEncode(SystemInfo.OsName)}} {{System.Net.WebUtility.HtmlEncode(SystemInfo.OsVersion)}} (Build {{SystemInfo.BuildNumber}})</p>
              <p><strong>CPU:</strong> {{System.Net.WebUtility.HtmlEncode(SystemInfo.CpuName)}} | <strong>GPU:</strong> {{System.Net.WebUtility.HtmlEncode(SystemInfo.GpuName)}}</p>
              <p><strong>RAM:</strong> {{availRam}} / {{totalRam}} {{L("ГБ", "GB")}} | <strong>{{L("Диск", "Drive")}}:</strong> {{System.Net.WebUtility.HtmlEncode(SystemInfo.SystemDriveSummary)}}</p>
              <p><strong>{{L("Применено твиков", "Applied tweaks")}}:</strong> {{AppliedCount}} / {{TotalCount}}</p>
            </div>
            <div class="card">
              <h2>{{L("Активные твики", "Active Tweaks")}}</h2>
              <table><thead><tr><th>{{L("Название", "Title")}}</th><th>{{L("Категория", "Category")}}</th><th>{{L("Риск", "Risk")}}</th><th>ID</th></tr></thead>
              <tbody>{{appliedRows}}</tbody></table>
            </div>
            </body>
            </html>
            """;

        try
        {
            System.IO.Directory.CreateDirectory(reportsDir);
            await System.IO.File.WriteAllTextAsync(path, html, new System.Text.UTF8Encoding(false));
            try
            {
                using var _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
                ShowSnackbar(L("HTML-отчёт сохранён и открыт.", "HTML report saved and opened."), null, null);
            }
            catch
            {
                ShowSnackbar(L($"HTML-отчёт сохранён: {path}", $"HTML report saved: {path}"), null, null);
            }
        }
        catch (Exception ex)
        {
            ShowSnackbar(L($"Ошибка сохранения отчёта: {ex.Message}", $"Failed to save HTML report: {ex.Message}"), null, null);
        }
    }

    [RelayCommand]
    private void ClearSearch() => SearchQuery = string.Empty;

    [RelayCommand]
    private void ResetAllFilters()
    {
        SearchQuery = string.Empty;
        SelectedCategory = null;
        SelectedRiskFilter = null;
        StateFilter = StateFilterMode.All;
        SortMode = TweakSortMode.Default;
        OnlyFavorites = false;
    }

    [RelayCommand]
    private void CopySystemSummary()
    {
        var header = L("=== Сводка о системе ApriTweaker ===", "=== ApriTweaker System Summary ===");
        var roleLabel = IsElevated ? L("Администратор", "Administrator") : L("Стандартный пользователь", "Standard User");
        var summary = $"""
            {header}
            {L("ОС", "OS")}: {SystemInfo.OsName} {SystemInfo.OsVersion} (Build {SystemInfo.BuildNumber})
            {L("Компьютер", "Machine")}: {SystemInfo.MachineName} ({SystemInfo.UserName})
            CPU: {SystemInfo.CpuName} ({SystemInfo.CpuCores} {L("потоков", "threads")})
            GPU: {SystemInfo.GpuName}
            RAM: {SystemInfo.AvailableRamGb} / {SystemInfo.TotalRamGb} {L("ГБ свободно", "GB free")}
            {L("Диск", "Drive")}: {SystemInfo.SystemDriveSummary}
            {L("Права", "Elevated")}: {roleLabel}
            {L("Применено твиков", "Tweaks Applied")}: {AppliedCount} / {TotalCount}
            """;

        try
        {
            System.Windows.Clipboard.SetText(summary);
            ShowSnackbar(L("Сводка о системе скопирована в буфер обмена.", "System summary copied to clipboard."), null, null);
        }
        catch
        {
            ShowSnackbar(L("Не удалось получить доступ к буферу обмена.", "Unable to access clipboard."), null, null);
        }
    }

    [RelayCommand]
    private void PreviewSafeFiltered()
    {
        var items = FilteredTweakItems
            .Where(t => t.RiskLevel == TweakRiskLevel.Safe && t.IsSupported && !t.IsApplied)
            .ToList();
        var desc = items.Count > 0
            ? L($"Найдено безопасных неприменённых твиков в текущем списке: {items.Count}. Для всех будет создан бэкап.", $"Found {items.Count} unapplied safe tweaks in the current list. Baseline backups will be created.")
            : L("Все безопасные твики в текущем списке уже применены.", "All safe tweaks in the current list are already applied.");
        OpenBatchPreview(L("Применить безопасные твики выборки", "Apply Safe Filtered Tweaks"), desc, L("Применить", "Apply"), items, isRevertMode: false);
    }

    [RelayCommand]
    private void PreviewRevertFiltered()
    {
        var items = FilteredTweakItems
            .Where(t => t.CanRevert)
            .ToList();
        var desc = items.Count > 0
            ? L($"Будут возвращены к исходному состоянию твики ({items.Count} шт.) из текущей выборки.", $"{items.Count} tweaks from the current view will be reverted to defaults.")
            : L("В текущем отфильтрованном списке нет применённых твиков для отката.", "No applied tweaks to revert in the current filtered view.");
        OpenBatchPreview(L("Откатить применённые твики выборки", "Revert Applied Filtered Tweaks"), desc, L("Откатить выбранные", "Revert Selected"), items, isRevertMode: true);
    }

    [RelayCommand]
    private void OpenPresetPreview(TweakPreset? preset)
    {
        if (preset is null) return;
        var localized = CatalogLocalization.LocalizePreset(preset, AppLocalization.CurrentLanguage);
        var idSet = localized.TweakIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var items = AllTweakItems.Where(t => idSet.Contains(t.Id) && t.IsSupported && !t.IsApplied).ToList();
        var desc = items.Count > 0
            ? L($"{localized.Description}\nБудет применено твиков: {items.Count}", $"{localized.Description}\nTweaks to apply: {items.Count}")
            : L($"{localized.Description}\nВсе твики этого пресета уже применены.", $"{localized.Description}\nAll tweaks in this preset are already applied.");
        OpenBatchPreview(L($"Пресет: {localized.Name}", $"Preset: {localized.Name}"), desc, L("Применить пресет", "Apply Preset"), items, isRevertMode: false);
    }

    private void OpenBatchPreview(
        string title,
        string description,
        string confirmLabel,
        List<TweakItemViewModel> items,
        bool isRevertMode,
        bool isRevertAllBackupsMode = false,
        Dictionary<string, string>? profileChoices = null)
    {
        _isRevertPreviewMode = isRevertMode;
        _isRevertAllBackupsMode = isRevertAllBackupsMode;
        _pendingPresetTweaks = items;
        _pendingProfileChoices = profileChoices;

        PresetPreviewItems.Clear();
        foreach (var item in items) PresetPreviewItems.Add(item);

        var effectiveDescription = description;
        var hasConflicts = false;
        if (!isRevertMode && items.Count > 0)
        {
            if (!IsElevated && items.Any(i => i.RequiresAdmin))
            {
                effectiveDescription += L(
                    "\n⚠ Часть твиков требует прав администратора — без повышения прав они завершатся ошибкой.",
                    "\n⚠ Some tweaks require Administrator privileges and will fail without elevation.");
            }

            var appliedOrPending = AllTweakItems
                .Where(t => t.IsApplied)
                .Select(t => t.Definition)
                .Concat(items.Select(i => i.Definition))
                .GroupBy(d => d.Id, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
            var pendingIds = items.Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var conflicts = TweakConflictDetector.FindConflicts(appliedOrPending)
                .Where(c => pendingIds.Contains(c.FirstTweakId) || pendingIds.Contains(c.SecondTweakId))
                .ToList();
            if (conflicts.Count > 0)
            {
                hasConflicts = true;
                var firstReason = AppLocalization.CurrentLanguage == "en" ? conflicts[0].ReasonEn : conflicts[0].ReasonRu;
                effectiveDescription += L(
                    $"\n⚠ Обнаружено конфликтов/пересечений: {conflicts.Count} ({firstReason})",
                    $"\n⚠ Detected {conflicts.Count} conflict(s)/overlap(s): ({firstReason})");
            }
        }

        HasHighRiskPreviewItems = !isRevertMode
            && (hasConflicts || items.Any(i => i.RiskLevel is TweakRiskLevel.Advanced or TweakRiskLevel.Expert));
        PresetPreviewTitle = title;
        PresetPreviewDescription = effectiveDescription;
        PresetPreviewConfirmLabel = confirmLabel;
        CanConfirmPresetPreview = items.Count > 0 || isRevertAllBackupsMode;
        IsPresetPreviewOpen = true;
    }

    [RelayCommand]
    private void PreviewRevertAllBackups()
    {
        if (BackupsHistory.Backups.Count == 0 || BackupsHistory.IsBusy || IsBatchRunning) return;

        var backupIds = BackupsHistory.Backups.Select(b => b.TweakId).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var items = AllTweakItems.Where(t => backupIds.Contains(t.Id)).ToList();
        var desc = string.Format(
            CultureInfo.CurrentCulture,
            AppLocalization.Get("S_RevertAllPreviewDesc", L(
                "Все сохранённые базовые снимки ({0}) будут восстановлены в реестре и службах Windows.",
                "All captured baseline snapshots ({0}) will be restored across registry, services, and tasks.")),
            BackupsHistory.Backups.Count);
        OpenBatchPreview(
            AppLocalization.Get("S_RevertAllPreviewTitle", L("Откатить все твики к исходному состоянию", "Revert All Tweaks to Baseline")),
            desc,
            AppLocalization.Get("S_RevertAllPreviewConfirm", L("Откатить всё", "Revert All")),
            items,
            isRevertMode: true,
            isRevertAllBackupsMode: true);
    }

    private async Task RunWithRestorePointAsync(string description, Func<Task> nextAction)
    {
        var ok = false;
        IsBatchRunning = true;
        BatchStatusText = L("Создание точки восстановления Windows...", "Creating Windows System Restore Point...");
        try
        {
            var (rpOk, msg) = await _restorePoints.CreateRestorePointAsync(description);
            ok = rpOk;
            ShowSnackbar(msg, null, null);
        }
        finally
        {
            if (!ok)
            {
                IsBatchRunning = false;
                BatchStatusText = string.Empty;
            }
        }

        if (!ok) return;

        try
        {
            await nextAction();
        }
        finally
        {
            IsBatchRunning = false;
            BatchStatusText = string.Empty;
        }
    }

    [RelayCommand]
    private async Task CreateRestoreAndConfirmPresetAsync()
    {
        IsPresetPreviewOpen = false;
        if (_pendingPresetTweaks.Count == 0 || IsBatchRunning) return;
        await RunWithRestorePointAsync($"ApriTweaker Batch {DateTime.Now:yyyy-MM-dd HH:mm}", ExecutePresetApplyCoreAsync);
    }

    [RelayCommand]
    private async Task ConfirmPresetApplyAsync()
    {
        IsPresetPreviewOpen = false;
        if (_isRevertAllBackupsMode)
        {
            _isRevertAllBackupsMode = false;
            await BackupsHistory.RevertAllCommand.ExecuteAsync(null);
            return;
        }
        if (_pendingPresetTweaks.Count == 0 || IsBatchRunning) return;

        IsBatchRunning = true;
        try
        {
            await ExecutePresetApplyCoreAsync();
        }
        finally
        {
            IsBatchRunning = false;
            BatchStatusText = string.Empty;
        }
    }

    private async Task ExecutePresetApplyCoreAsync()
    {
        if (_pendingPresetTweaks.Count == 0) return;

        var choiceMap = _pendingProfileChoices;
        _pendingProfileChoices = null;

        var defs = _pendingPresetTweaks.Select(t => t.Definition).ToList();
        if (_isRevertPreviewMode)
        {
            var revertedDefs = new List<TweakDefinition>();
            for (var i = 0; i < defs.Count; i++)
            {
                var title = CatalogLocalization.GetTweakText(defs[i], AppLocalization.CurrentLanguage).Title;
                BatchStatusText = L($"Откат ({i + 1}/{defs.Count}): {title}", $"Reverting ({i + 1}/{defs.Count}): {title}");
                var res = await _engine.RevertAsync(defs[i]);
                if (res.Success) revertedDefs.Add(defs[i]);
            }
            var restarted = await ApplyComponentRestartsAsync(revertedDefs);
            await RefreshStatesInternalAsync(cancelInFlight: true);
            await BackupsHistory.LoadAsync();
            var revertMsg = string.IsNullOrEmpty(restarted)
                ? L($"Выполнен откат {revertedDefs.Count} из {defs.Count} твиков.", $"Reverted {revertedDefs.Count} of {defs.Count} tweaks.")
                : L($"Выполнен откат {revertedDefs.Count} из {defs.Count} твиков. Обновлено: {restarted}.", $"Reverted {revertedDefs.Count} of {defs.Count} tweaks. Updated: {restarted}.");
            ShowSnackbar(revertMsg, null, null);
        }
        else
        {
            var appliedDefs = new List<TweakDefinition>();
            for (var i = 0; i < defs.Count; i++)
            {
                var title = CatalogLocalization.GetTweakText(defs[i], AppLocalization.CurrentLanguage).Title;
                BatchStatusText = L($"Применение ({i + 1}/{defs.Count}): {title}", $"Applying ({i + 1}/{defs.Count}): {title}");
                var res = choiceMap is not null && choiceMap.TryGetValue(defs[i].Id, out var choiceValue)
                    ? await _engine.ApplyWithValueAsync(defs[i], choiceValue)
                    : await _engine.ApplyAsync(defs[i]);
                if (res.Success) appliedDefs.Add(defs[i]);
            }
            var restarted = await ApplyComponentRestartsAsync(appliedDefs);
            await RefreshStatesInternalAsync(cancelInFlight: true);
            await BackupsHistory.LoadAsync();

            var applyMsg = string.IsNullOrEmpty(restarted)
                ? L($"Пресет применён: {appliedDefs.Count} из {defs.Count} твиков.", $"Preset applied: {appliedDefs.Count} of {defs.Count} tweaks.")
                : L($"Пресет применён ({appliedDefs.Count}/{defs.Count}). Перезапущено: {restarted}.", $"Preset applied ({appliedDefs.Count}/{defs.Count}). Restarted: {restarted}.");
            ShowSnackbar(applyMsg, null, null);
        }
    }

    [RelayCommand]
    private void CancelPresetPreview()
    {
        IsPresetPreviewOpen = false;
        _isRevertAllBackupsMode = false;
        _pendingProfileChoices = null;
    }

    [RelayCommand]
    private async Task ExportProfileAsync()
    {
        var activeItems = AllTweakItems
            .Where(t => t.IsApplied || (t.HasChoices && t.SelectedChoice is not null && t.State == TweakState.Custom))
            .ToList();
        var ids = activeItems.Select(t => t.Id).ToList();
        var choices = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in activeItems.Where(t => t.HasChoices && t.SelectedChoice is not null))
        {
            var raw = item.SelectedChoice!.Value.ToString();
            if (!string.IsNullOrWhiteSpace(raw))
            {
                choices[item.Id] = raw;
            }
        }

        await BackupsHistory.ExportProfileDataAsync(ids, choices.Count > 0 ? choices : null);
    }

    [RelayCommand]
    private async Task ImportProfileAsync()
    {
        await BackupsHistory.ImportProfileCommand.ExecuteAsync(profile =>
        {
            var choiceMap = profile.ChoiceValues is not null && profile.ChoiceValues.Count > 0
                ? new Dictionary<string, string>(profile.ChoiceValues, StringComparer.OrdinalIgnoreCase)
                : null;
            var idSet = (profile.TweakIds ?? [])
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            if (choiceMap is not null)
            {
                foreach (var cid in choiceMap.Keys)
                {
                    if (!string.IsNullOrWhiteSpace(cid)) idSet.Add(cid);
                }
            }

            var items = AllTweakItems
                .Where(t => idSet.Contains(t.Id) && t.IsSupported && (!t.IsApplied || (choiceMap is not null && choiceMap.ContainsKey(t.Id))))
                .ToList();
            OpenBatchPreview(
                L($"Импорт профиля: {profile.Name}", $"Import Profile: {profile.Name}"),
                L($"{profile.Description}\nНовых твиков к применению: {items.Count}", $"{profile.Description}\nNew tweaks to apply: {items.Count}"),
                L("Применить профиль", "Apply Profile"),
                items,
                isRevertMode: false,
                profileChoices: choiceMap);
        });
    }

    [RelayCommand]
    private async Task CreateRestorePointAsync()
    {
        BatchStatusText = L("Создание точки восстановления...", "Creating System Restore Point...");
        IsBatchRunning = true;
        try
        {
            var (_, msg) = await _restorePoints.CreateRestorePointAsync($"ApriTweaker {DateTime.Now:yyyy-MM-dd HH:mm}");
            await BackupsHistory.LoadAsync();
            ShowSnackbar(msg, null, null);
        }
        catch (Exception ex)
        {
            ShowSnackbar(L($"Ошибка создания точки восстановления: {ex.Message}", $"Failed to create restore point: {ex.Message}"), null, null);
        }
        finally
        {
            IsBatchRunning = false;
            BatchStatusText = string.Empty;
        }
    }

    [RelayCommand]
    private void PromptRestartComputer()
    {
        ShowSnackbar(
            L("Для завершения некоторых изменений нужна перезагрузка ПК.", "A PC restart is required to finish applying some changes."),
            L("Перезагрузить", "Restart Now"),
            () =>
            {
                try
                {
                    using var _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SystemExecutablePaths.System32("shutdown.exe"), "/r /t 5")
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false
                    });
                }
                catch (Exception ex)
                {
                    ShowSnackbar(L($"Не удалось запустить перезагрузку: {ex.Message}", $"Failed to initiate restart: {ex.Message}"), null, null);
                }
            });
    }

    [RelayCommand]
    private void RestartElevated()
    {
        if (ElevationHelper.RestartAsAdministrator())
        {
            System.Windows.Application.Current.Shutdown();
        }
        else
        {
            ShowSnackbar(L("Перезапуск от имени администратора отменён.", "Administrator elevation was cancelled."), null, null);
        }
    }

    [RelayCommand]
    private void InvokeSnackbarAction()
    {
        IsSnackbarVisible = false;
        _snackbarActionCallback?.Invoke();
    }

    [RelayCommand]
    private void DismissSnackbar() => IsSnackbarVisible = false;

    private Task HandleToggleTweakAsync(TweakItemViewModel item, bool apply)
    {
        if (apply && item.RiskLevel is TweakRiskLevel.Advanced or TweakRiskLevel.Expert)
        {
            item.NotifyStateRefreshed();
            OpenRiskConfirmation(item, pendingChoiceValue: null);
            return Task.CompletedTask;
        }

        return ExecuteToggleTweakAsync(item, apply);
    }

    private void OpenRiskConfirmation(TweakItemViewModel item, object? pendingChoiceValue)
    {
        _pendingRiskItem = item;
        _pendingRiskChoiceValue = pendingChoiceValue;
        var isEn = AppLocalization.CurrentLanguage == "en";
        RiskConfirmTitle = isEn
            ? $"Confirm {item.RiskLevel} Tweak"
            : $"Подтверждение: уровень «{(item.RiskLevel == TweakRiskLevel.Expert ? "Эксперт" : "Продвинутый")}»";
        RiskConfirmDescription = isEn
            ? $"«{item.Title}» makes deep system modifications. Creating a System Restore Point first is recommended."
            : $"Твик «{item.Title}» вносит глубокие системные изменения. Перед применением рекомендуется создать точку восстановления Windows.";
        RiskConfirmDetails = item.TechnicalTargetsSummary;
        IsRiskConfirmExpert = pendingChoiceValue is null && item.RiskLevel == TweakRiskLevel.Expert && IsElevated;
        UseTrustedInstallerForRisk = false;
        IsRiskConfirmOpen = true;
    }

    [RelayCommand]
    private void CancelRiskConfirm()
    {
        var item = _pendingRiskItem;
        var wasChoice = _pendingRiskChoiceValue is not null;
        IsRiskConfirmOpen = false;
        IsRiskConfirmExpert = false;
        UseTrustedInstallerForRisk = false;
        _pendingRiskItem = null;
        _pendingRiskChoiceValue = null;
        if (item is not null && wasChoice && item.HasChoices)
        {
            RunSafeFireAndForget(SyncItemChoiceAsync(item), item.Title);
        }
    }

    private async Task SyncItemChoiceAsync(TweakItemViewModel item)
    {
        item.SyncSelectedChoice(await _engine.ReadPrimaryValueAsync(item.Definition));
    }

    [RelayCommand]
    private async Task ConfirmRiskApplyAsync()
    {
        var item = _pendingRiskItem;
        var choiceVal = _pendingRiskChoiceValue;
        var runAsTi = IsRiskConfirmExpert && UseTrustedInstallerForRisk;
        IsRiskConfirmOpen = false;
        IsRiskConfirmExpert = false;
        UseTrustedInstallerForRisk = false;
        _pendingRiskItem = null;
        _pendingRiskChoiceValue = null;
        if (item is not null)
        {
            if (choiceVal is not null)
                await ExecuteChoiceTweakAsync(item, choiceVal);
            else
                await ExecuteToggleTweakAsync(item, apply: true, useTrustedInstaller: runAsTi);
        }
    }

    [RelayCommand]
    private async Task CreateRestorePointAndApplyRiskAsync()
    {
        var item = _pendingRiskItem;
        var choiceVal = _pendingRiskChoiceValue;
        var runAsTi = IsRiskConfirmExpert && UseTrustedInstallerForRisk;
        IsRiskConfirmOpen = false;
        IsRiskConfirmExpert = false;
        UseTrustedInstallerForRisk = false;
        _pendingRiskItem = null;
        _pendingRiskChoiceValue = null;
        if (item is null) return;

        await RunWithRestorePointAsync(
            $"ApriTweaker {item.Id}",
            () => choiceVal is not null
                ? ExecuteChoiceTweakAsync(item, choiceVal)
                : ExecuteToggleTweakAsync(item, apply: true, useTrustedInstaller: runAsTi));
    }

    private Task ExecuteToggleTweakAsync(TweakItemViewModel item, bool apply, bool useTrustedInstaller = false)
    {
        return RunItemOperationAsync(
            item,
            () => apply
                ? (useTrustedInstaller
                    ? _engine.ApplyAsTrustedInstallerAsync(item.Definition)
                    : _engine.ApplyAsync(item.Definition))
                : _engine.RevertAsync(item.Definition),
            restarted => apply
                ? (string.IsNullOrEmpty(restarted)
                    ? L($"«{item.Title}» применён.", $"Applied \"{item.Title}\".")
                    : L($"«{item.Title}» применён. Перезапущено: {restarted}.", $"Applied \"{item.Title}\". Restarted: {restarted}."))
                : (string.IsNullOrEmpty(restarted)
                    ? L($"«{item.Title}» возвращён к исходному состоянию.", $"Reverted \"{item.Title}\" to default.")
                    : L($"«{item.Title}» возвращён к исходному состоянию. Перезапущено: {restarted}.", $"Reverted \"{item.Title}\" to default. Restarted: {restarted}.")),
            allowUndo: apply,
            includeAdminHint: apply);
    }

    private Task HandleRevertTweakAsync(TweakItemViewModel item) =>
        RunItemOperationAsync(
            item,
            () => _engine.RevertAsync(item.Definition),
            restarted => string.IsNullOrEmpty(restarted)
                ? L($"Откат «{item.Title}» выполнен.", $"Reverted \"{item.Title}\".")
                : L($"Откат «{item.Title}» выполнен. Перезапущено: {restarted}.", $"Reverted \"{item.Title}\". Restarted: {restarted}."));

    private Task HandleChoiceTweakAsync(TweakItemViewModel item, object chosenValue)
    {
        if (item.RiskLevel is TweakRiskLevel.Advanced or TweakRiskLevel.Expert)
        {
            OpenRiskConfirmation(item, chosenValue);
            return Task.CompletedTask;
        }
        return ExecuteChoiceTweakAsync(item, chosenValue);
    }

    private Task ExecuteChoiceTweakAsync(TweakItemViewModel item, object chosenValue) =>
        RunItemOperationAsync(
            item,
            () => _engine.ApplyWithValueAsync(item.Definition, chosenValue),
            restarted => string.IsNullOrEmpty(restarted)
                ? L($"Параметр «{item.Title}» применён.", $"Option applied for \"{item.Title}\".")
                : L($"Параметр «{item.Title}» применён. Перезапущено: {restarted}.", $"Option applied for \"{item.Title}\". Restarted: {restarted}."));

    private async Task RunItemOperationAsync(
        TweakItemViewModel item,
        Func<Task<TweakExecutionResult>> action,
        Func<string, string> buildSuccessMessage,
        bool allowUndo = false,
        bool includeAdminHint = false)
    {
        if (item.IsBusy) return;
        item.IsBusy = true;
        try
        {
            var result = await action();
            item.State = result.ResultingState;
            item.StatusMessage = result.Success ? null : result.Message;
            if (item.HasChoices)
            {
                item.SyncSelectedChoice(await _engine.ReadPrimaryValueAsync(item.Definition));
            }
            item.NotifyStateRefreshed();
            UpdateAppliedCounter();
            await RefreshDriftTrackingAsync();
            await BackupsHistory.LoadAsync();

            if (!result.Success)
            {
                if (includeAdminHint && item.RequiresAdmin && !IsElevated)
                {
                    ShowSnackbar(
                        L($"Не удалось применить «{item.Title}»: Нужны права администратора.", $"Failed to apply \"{item.Title}\": Administrator privileges required."),
                        L("Перезапуск (Admin)", "Relaunch (Admin)"),
                        RestartElevated);
                }
                else
                {
                    ShowSnackbar(
                        includeAdminHint
                            ? L($"Не удалось применить «{item.Title}»: {result.Message}", $"Failed to apply \"{item.Title}\": {result.Message}")
                            : result.Message,
                        null,
                        null);
                }
                return;
            }

            var restarted = await ApplyComponentRestartsAsync([item.Definition]);
            var msg = buildSuccessMessage(restarted);
            if (allowUndo)
            {
                ShowSnackbar(msg, L("Отменить", "Undo"), () => RunSafeFireAndForget(HandleRevertTweakAsync(item), item.Title));
            }
            else
            {
                ShowSnackbar(msg, null, null);
            }
        }
        catch (Exception ex)
        {
            item.StatusMessage = ex.Message;
            item.NotifyStateRefreshed();
            ShowSnackbar(L($"Ошибка операции «{item.Title}»: {ex.Message}", $"Operation failed for \"{item.Title}\": {ex.Message}"), null, null);
        }
        finally
        {
            item.IsBusy = false;
        }
    }

    private async Task<string> ApplyComponentRestartsAsync(IReadOnlyList<TweakDefinition> tweaks)
    {
        if (tweaks.Count == 0) return string.Empty;
        if (tweaks.Any(d => d.RequiresRestart))
        {
            NeedsRestart = true;
        }

        var restarted = await _componentRestart.RestartForTweaksAsync(tweaks);
        return ComponentRestartHelper.FormatRestartedComponents(restarted);
    }

    private void ApplyFilter()
    {
        var matched = new List<TweakItemViewModel>(AllTweakItems.Count);
        var onlyFav = OnlyFavorites;
        var cat = SelectedCategory;
        var risk = SelectedRiskFilter;
        var state = StateFilter;
        var query = SearchQuery;

        foreach (var item in AllTweakItems)
        {
            if (onlyFav && !item.IsFavorite) continue;
            if (cat.HasValue && item.Category != cat.Value) continue;
            if (risk.HasValue && item.RiskLevel != risk.Value) continue;
            if (state == StateFilterMode.AppliedOnly && !item.IsApplied) continue;
            if (state == StateFilterMode.DefaultOnly && item.State != TweakState.Default) continue;
            if (state == StateFilterMode.CustomOnly && item.State != TweakState.Custom) continue;
            if (!item.MatchesQuery(query)) continue;
            matched.Add(item);
        }

        switch (SortMode)
        {
            case TweakSortMode.AppliedFirst:
                matched.Sort(static (a, b) =>
                {
                    var cmp = b.IsApplied.CompareTo(a.IsApplied);
                    return cmp != 0 ? cmp : string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase);
                });
                break;
            case TweakSortMode.SafeFirst:
                matched.Sort(static (a, b) =>
                {
                    var cmp = a.RiskLevel.CompareTo(b.RiskLevel);
                    return cmp != 0 ? cmp : string.Compare(a.Title, b.Title, StringComparison.CurrentCultureIgnoreCase);
                });
                break;
            case TweakSortMode.Alphabetical:
                matched.Sort(static (a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
                break;
        }

        FilteredTweakItems.ReplaceAll(matched);
    }

    private void UpdateAppliedCounter()
    {
        Span<int> appliedPerCat = stackalloc int[16];
        var totalApplied = 0;
        foreach (var t in AllTweakItems)
        {
            if (!t.IsApplied) continue;
            totalApplied++;
            var idx = (int)t.Category;
            if ((uint)idx < (uint)appliedPerCat.Length)
                appliedPerCat[idx]++;
        }

        AppliedCount = totalApplied;
        foreach (var summary in CategorySummaries)
        {
            var idx = (int)summary.Category;
            summary.AppliedCount = (uint)idx < (uint)appliedPerCat.Length ? appliedPerCat[idx] : 0;
        }
    }

    private void InitCategorySummaries()
    {
        Span<int> totalPerCat = stackalloc int[16];
        foreach (var t in AllTweakItems)
        {
            var idx = (int)t.Category;
            if ((uint)idx < (uint)totalPerCat.Length)
                totalPerCat[idx]++;
        }

        (TweakCategory Category, string Title)[] categories =
        [
            (TweakCategory.Privacy, AppLocalization.Get("S_CatPrivacy", L("Приватность и телеметрия", "Privacy & Telemetry"))),
            (TweakCategory.AiAndDebloat, AppLocalization.Get("S_CatAiDebloat", L("AI и Деблоат", "AI & Debloat"))),
            (TweakCategory.Interface, AppLocalization.Get("S_CatInterface", L("Интерфейс и Проводник", "UI & Explorer"))),
            (TweakCategory.Performance, AppLocalization.Get("S_CatPerformance", L("Производительность и игры", "Performance & Gaming"))),
            (TweakCategory.Services, AppLocalization.Get("S_CatServices", L("Службы и задачи", "Services & Tasks"))),
            (TweakCategory.Network, AppLocalization.Get("S_CatNetwork", L("Сеть и трафик", "Network & Traffic"))),
            (TweakCategory.Security, AppLocalization.Get("S_CatSecurity", L("Безопасность и UAC", "Security & UAC"))),
            (TweakCategory.System, AppLocalization.Get("S_CatSystem", L("Система и обновления", "System & Updates")))
        ];

        foreach (var (cat, title) in categories)
        {
            var idx = (int)cat;
            var total = (uint)idx < (uint)totalPerCat.Length ? totalPerCat[idx] : 0;
            CategorySummaries.Add(new CategorySummaryItem(cat, title, total));
        }
    }

    private void UpdateCategorySummaries()
    {
        Span<int> appliedPerCat = stackalloc int[16];
        foreach (var t in AllTweakItems)
        {
            if (!t.IsApplied) continue;
            var idx = (int)t.Category;
            if ((uint)idx < (uint)appliedPerCat.Length)
                appliedPerCat[idx]++;
        }

        foreach (var summary in CategorySummaries)
        {
            var idx = (int)summary.Category;
            summary.AppliedCount = (uint)idx < (uint)appliedPerCat.Length ? appliedPerCat[idx] : 0;
        }
    }

    private void ShowSnackbar(string message, string? actionLabel, Action? actionCallback)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            dispatcher.InvokeAsync(() => ActivateSnackbar(message, actionLabel, actionCallback));
            return;
        }
        ActivateSnackbar(message, actionLabel, actionCallback);
    }

    private void ActivateSnackbar(string message, string? actionLabel, Action? actionCallback)
    {
        if (_isDisposed) return;

        var nextCts = new CancellationTokenSource();
        CancelSafe(Interlocked.Exchange(ref _snackbarCts, nextCts));

        SnackbarMessage = message;
        SnackbarActionLabel = actionLabel;
        _snackbarActionCallback = actionCallback;
        IsSnackbarVisible = true;

        _ = AutoDismissSnackbarAsync(nextCts);
    }

    private async Task AutoDismissSnackbarAsync(CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(5500, cts.Token);
            if (!cts.IsCancellationRequested && !_isDisposed && ReferenceEquals(_snackbarCts, cts))
            {
                IsSnackbarVisible = false;
            }
        }
        catch (OperationCanceledException)
        {
            // Replaced by a newer snackbar or cleaned up.
        }
        finally
        {
            Interlocked.CompareExchange(ref _snackbarCts, null, cts);
            cts.Dispose();
        }
    }
}
