using System.Collections.ObjectModel;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public sealed partial class BackupsHistoryViewModel : ObservableObject
{
    private readonly IBackupStore _backups;
    private readonly IAuditLogger _audit;
    private readonly ITweakEngine _engine;
    private readonly IProfileService _profileService;
    private readonly IFileDialogService _fileDialogs;
    private readonly Func<IReadOnlyList<TweakDefinition>> _getCatalog;
    private readonly Func<Task> _refreshCatalogStatesAsync;
    private readonly Action<string, string?, Action?> _showSnackbar;
    private readonly IComponentRestartService _componentRestart;
    private readonly Action? _onRestartRequired;
    private bool _isLoading;
    private bool _pendingReload;

    public ObservableCollection<TweakBackupRecord> Backups { get; } = [];
    public ObservableCollection<AuditLogEntry> AuditEntries { get; } = [];
    public ObservableCollection<AuditLogEntry> FilteredAuditEntries { get; } = [];

    [ObservableProperty]
    private string _historySearch = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    public BackupsHistoryViewModel(
        IBackupStore backups,
        IAuditLogger audit,
        ITweakEngine engine,
        IProfileService profileService,
        IFileDialogService fileDialogs,
        IReadOnlyList<TweakDefinition> catalog,
        Func<Task> refreshCatalogStatesAsync,
        Action<string, string?, Action?> showSnackbar,
        IComponentRestartService? componentRestart = null,
        Action? onRestartRequired = null)
        : this(backups, audit, engine, profileService, fileDialogs, () => catalog, refreshCatalogStatesAsync, showSnackbar, componentRestart, onRestartRequired)
    {
    }

    public BackupsHistoryViewModel(
        IBackupStore backups,
        IAuditLogger audit,
        ITweakEngine engine,
        IProfileService profileService,
        IFileDialogService fileDialogs,
        Func<IReadOnlyList<TweakDefinition>> getCatalog,
        Func<Task> refreshCatalogStatesAsync,
        Action<string, string?, Action?> showSnackbar,
        IComponentRestartService? componentRestart = null,
        Action? onRestartRequired = null)
    {
        _backups = backups;
        _audit = audit;
        _engine = engine;
        _profileService = profileService;
        _fileDialogs = fileDialogs;
        _getCatalog = getCatalog;
        _refreshCatalogStatesAsync = refreshCatalogStatesAsync;
        _showSnackbar = showSnackbar;
        _componentRestart = componentRestart ?? new NoOpComponentRestartService();
        _onRestartRequired = onRestartRequired;
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (_isLoading)
        {
            _pendingReload = true;
            return;
        }

        _isLoading = true;
        try
        {
            do
            {
                _pendingReload = false;
                await RefreshDataCoreAsync();
            }
            while (_pendingReload);
        }
        catch (Exception ex)
        {
            _showSnackbar(AppLocalization.Pick($"Ошибка загрузки истории: {ex.Message}", $"Failed to load history: {ex.Message}"), null, null);
        }
        finally
        {
            _isLoading = false;
        }
    }

    private async Task RefreshDataCoreAsync()
    {
        var backupList = await _backups.GetAllBackupsAsync();
        var logList = await _audit.GetEntriesAsync(300);

        Backups.Clear();
        foreach (var b in backupList) Backups.Add(b);

        AuditEntries.Clear();
        foreach (var l in logList) AuditEntries.Add(l);
        ApplyHistoryFilter();
    }

    partial void OnHistorySearchChanged(string value) => ApplyHistoryFilter();

    public void ApplyHistoryFilter()
    {
        FilteredAuditEntries.Clear();
        foreach (var entry in AuditEntries)
        {
            if (string.IsNullOrWhiteSpace(HistorySearch)
                || entry.TweakTitle.Contains(HistorySearch, StringComparison.OrdinalIgnoreCase)
                || entry.TweakId.Contains(HistorySearch, StringComparison.OrdinalIgnoreCase)
                || entry.Message.Contains(HistorySearch, StringComparison.OrdinalIgnoreCase)
                || entry.Action.ToString().Contains(HistorySearch, StringComparison.OrdinalIgnoreCase))
            {
                FilteredAuditEntries.Add(entry);
            }
        }
    }

    [RelayCommand]
    private async Task RevertBackupAsync(TweakBackupRecord? record)
    {
        if (record is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var catalog = _getCatalog();
            var def = catalog.FirstOrDefault(t => t.Id.Equals(record.TweakId, StringComparison.OrdinalIgnoreCase));
            var res = def is not null
                ? await _engine.RevertAsync(def)
                : await _engine.RevertOrphanBackupAsync(record);

            var label = def is not null
                ? CatalogLocalization.GetTweakText(def, AppLocalization.CurrentLanguage).Title
                : record.TweakTitle;
            var message = res.Success
                ? AppLocalization.Pick($"Откачен твик «{label}»", $"Reverted tweak \"{label}\"")
                : res.Message;
            if (res.Success && def is not null)
            {
                if (def.RequiresRestart)
                {
                    _onRestartRequired?.Invoke();
                }
                var restarted = ComponentRestartHelper.FormatRestartedComponents(
                    await _componentRestart.RestartForTweaksAsync([def]));
                if (!string.IsNullOrEmpty(restarted))
                {
                    message = AppLocalization.Pick($"{message}. Обновлено: {restarted}.", $"{message}. Updated: {restarted}.");
                }
            }
            _showSnackbar(message, null, null);
            await RefreshDataCoreAsync();
            await _refreshCatalogStatesAsync();
        }
        catch (Exception ex)
        {
            _showSnackbar(AppLocalization.Pick($"Ошибка отката: {ex.Message}", $"Revert failed: {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RevertAllAsync()
    {
        if (IsBusy || Backups.Count == 0) return;
        IsBusy = true;
        try
        {
            var catalog = _getCatalog();
            var results = await _engine.RevertAllBackedUpAsync(catalog);
            var ok = results.Count(r => r.Success);
            var revertedDefs = results
                .Where(r => r.Success)
                .Select(r => catalog.FirstOrDefault(t => t.Id.Equals(r.TweakId, StringComparison.OrdinalIgnoreCase)))
                .Where(t => t is not null)
                .Cast<TweakDefinition>()
                .ToList();

            if (revertedDefs.Any(d => d.RequiresRestart))
            {
                _onRestartRequired?.Invoke();
            }

            var restarted = ComponentRestartHelper.FormatRestartedComponents(
                await _componentRestart.RestartForTweaksAsync(revertedDefs));
            var message = string.IsNullOrEmpty(restarted)
                ? AppLocalization.Pick($"Выполнен откат {ok} из {results.Count} твиков к исходному состоянию.", $"Reverted {ok} of {results.Count} tweaks to baseline.")
                : AppLocalization.Pick($"Выполнен откат {ok} из {results.Count} твиков. Обновлено: {restarted}.", $"Reverted {ok} of {results.Count} tweaks. Updated: {restarted}.");
            _showSnackbar(message, null, null);
            await RefreshDataCoreAsync();
            await _refreshCatalogStatesAsync();
        }
        catch (Exception ex)
        {
            _showSnackbar(AppLocalization.Pick($"Ошибка массового отката: {ex.Message}", $"Batch revert failed: {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ClearAuditLogAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await _audit.ClearAsync();
            await RefreshDataCoreAsync();
            _showSnackbar(AppLocalization.Pick("Журнал аудита очищен.", "Audit log cleared."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(AppLocalization.Pick($"Ошибка очистки журнала: {ex.Message}", $"Failed to clear audit log: {ex.Message}"), null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenBackupsFolder()
    {
        try
        {
            var dir = System.IO.Path.Combine(ApriTweaker.Engine.Services.AppDataPaths.GetRootDirectory(), "Backups");
            System.IO.Directory.CreateDirectory(dir);
            using var _ = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dir) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _showSnackbar($"{AppLocalization.Pick("Не удалось открыть папку бэкапов: ", "Failed to open backups folder: ")}{ex.Message}", null, null);
        }
    }

    public Task ExportProfileDataAsync(IEnumerable<string> appliedIds, Dictionary<string, string>? choiceValues = null) =>
        ExportActiveProfileInternalAsync(appliedIds, choiceValues);

    private async Task ExportActiveProfileInternalAsync(IEnumerable<string> appliedIds, Dictionary<string, string>? choiceValues)
    {
        var list = appliedIds.ToList();
        var path = _fileDialogs.PickSaveJsonPath($"apritweaker-profile-{DateTime.Now:yyyyMMdd}.json");
        if (string.IsNullOrWhiteSpace(path)) return;

        var profile = new TweakProfile
        {
            Name = AppLocalization.Pick("Персональный профиль ApriTweaker", "Personal ApriTweaker Profile"),
            AppVersion = AppearanceViewModel.CurrentAppVersion,
            Description = AppLocalization.Pick(
                $"Экспортировано {list.Count} активных твиков с {Environment.MachineName}",
                $"Exported {list.Count} active tweaks from {Environment.MachineName}"),
            TweakIds = list,
            ChoiceValues = choiceValues
        };

        try
        {
            await _profileService.ExportAsync(path, profile);
            _showSnackbar(AppLocalization.Pick($"Профиль сохранён ({list.Count} твиков).", $"Profile saved ({list.Count} tweaks)."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(AppLocalization.Pick($"Ошибка сохранения профиля: {ex.Message}", $"Failed to save profile: {ex.Message}"), null, null);
        }
    }

    [RelayCommand]
    private async Task ImportProfileAsync(Action<TweakProfile> onProfileLoaded)
    {
        var path = _fileDialogs.PickOpenJsonPath();
        if (string.IsNullOrWhiteSpace(path)) return;

        try
        {
            var profile = await _profileService.ImportAsync(path);
            onProfileLoaded(profile);
        }
        catch (Exception ex)
        {
            _showSnackbar($"{AppLocalization.Pick("Ошибка чтения профиля: ", "Failed to read profile: ")}{ex.Message}", null, null);
        }
    }
}
