using ApriTweaker.Catalog;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public sealed partial class FlbTweakItemViewModel : ObservableObject
{
    private readonly Func<FlbTweakItemViewModel, bool, Task> _onToggled;
    private readonly Func<FlbTweakItemViewModel, Task> _onRevert;
    private bool _suppressToggle;

    public FlbTweakEntry Entry { get; }
    public TweakDefinition Definition => Entry.Definition;
    public FlbSubsection Subsection => Entry.Subsection;
    public string SourceFile => Entry.SourceFile;
    public string Id => Definition.Id;
    public string Title => Definition.Title;
    public string Description => Definition.Description;
    public TweakRiskLevel Risk => Definition.RiskLevel;
    public string RiskLabel => Risk switch
    {
        TweakRiskLevel.Safe => AppLocalization.Pick("Безопасно", "Safe"),
        TweakRiskLevel.Moderate => AppLocalization.Pick("Умеренно", "Moderate"),
        _ => AppLocalization.Pick("Продвинутый", "Advanced")
    };
    public string OperationsBadge => $"{Definition.Operations.Count} op · {SourceFile}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsApplied))]
    [NotifyPropertyChangedFor(nameof(StateLabel))]
    private TweakState _state = TweakState.Unknown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    public bool IsApplied => State == TweakState.Applied;
    public string StateLabel => State switch
    {
        TweakState.Applied => AppLocalization.Pick("Применён", "Applied"),
        TweakState.Default => AppLocalization.Pick("По умолчанию", "Default"),
        TweakState.Custom => AppLocalization.Pick("Изменён", "Custom"),
        _ => "—"
    };

    private bool _isChecked;
    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (SetProperty(ref _isChecked, value) && !_suppressToggle)
            {
                _ = _onToggled(this, value);
            }
        }
    }

    public FlbTweakItemViewModel(
        FlbTweakEntry entry,
        Func<FlbTweakItemViewModel, bool, Task> onToggled,
        Func<FlbTweakItemViewModel, Task> onRevert)
    {
        Entry = entry;
        _onToggled = onToggled;
        _onRevert = onRevert;
    }

    public void SyncStateSilent(TweakState state)
    {
        _suppressToggle = true;
        try
        {
            State = state;
            IsChecked = state == TweakState.Applied;
        }
        finally
        {
            _suppressToggle = false;
        }
    }

    [RelayCommand]
    private Task RevertAsync() => _onRevert(this);

    public void NotifyLocalizedChanged()
    {
        OnPropertyChanged(nameof(RiskLabel));
        OnPropertyChanged(nameof(StateLabel));
    }
}

public sealed partial class FlbTweaksViewModel : ObservableObject
{
    private readonly ITweakEngine _engine;
    private readonly IComponentRestartService _componentRestart;
    private readonly Action<string, string?, Action?> _showSnackbar;
    private readonly Action _markNeedsRestart;
    private readonly List<FlbTweakItemViewModel> _allItems = [];

    [ObservableProperty]
    private FlbSubsection? _selectedSubsection;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    [ObservableProperty]
    private int _appliedCount;

    [ObservableProperty]
    private int _totalCount;

    public bool IsNotBusy => !IsBusy;
    public BulkObservableCollection<FlbTweakItemViewModel> FilteredItems { get; } = [];

    public FlbTweaksViewModel(
        ITweakEngine engine,
        IComponentRestartService componentRestart,
        Action<string, string?, Action?> showSnackbar,
        Action markNeedsRestart)
    {
        _engine = engine;
        _componentRestart = componentRestart;
        _showSnackbar = showSnackbar;
        _markNeedsRestart = markNeedsRestart;

        foreach (var entry in FlbTweaksCatalog.GetAll())
        {
            _allItems.Add(new FlbTweakItemViewModel(entry, HandleToggleAsync, HandleRevertAsync));
        }

        TotalCount = _allItems.Count;
        ApplyFilter();
    }

    private static string L(string ru, string en) => AppLocalization.Pick(ru, en);

    partial void OnSearchQueryChanged(string value) => ApplyFilter();
    partial void OnSelectedSubsectionChanged(FlbSubsection? value) => ApplyFilter();

    [RelayCommand]
    private void SelectSubsection(string? key)
    {
        SelectedSubsection = key switch
        {
            "Privacy" => FlbSubsection.PrivacyAndTelemetry,
            "Explorer" => FlbSubsection.ExplorerAndUi,
            "ContextMenu" => FlbSubsection.ContextMenu,
            "Performance" => FlbSubsection.PerformanceAndPower,
            "System" => FlbSubsection.SystemAndServices,
            "Security" => FlbSubsection.SecurityAndApps,
            _ => null
        };
    }

    [RelayCommand]
    public async Task RefreshStatesAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var defs = _allItems.Select(i => i.Definition).ToList();
            var snapshots = await _engine.DetectAllAsync(defs);
            var applied = 0;
            foreach (var item in _allItems)
            {
                if (snapshots.TryGetValue(item.Id, out var snap))
                {
                    item.SyncStateSilent(snap.State);
                    if (snap.State == TweakState.Applied) applied++;
                }
            }
            AppliedCount = applied;
        }
        catch (Exception ex)
        {
            _showSnackbar($"FLBTWEAKS: {ex.Message}", null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ApplySafeVisibleAsync()
    {
        if (IsBusy) return;
        var targets = FilteredItems.Where(i => i.Risk == TweakRiskLevel.Safe && !i.IsApplied).ToList();
        if (targets.Count == 0)
        {
            _showSnackbar(L("Все безопасные твики в этом разделе уже применены.", "All safe tweaks in this section are already applied."), null, null);
            return;
        }

        IsBusy = true;
        try
        {
            var appliedDefs = new List<TweakDefinition>();
            var okCount = 0;
            foreach (var item in targets)
            {
                var res = await _engine.ApplyAsync(item.Definition);
                item.SyncStateSilent(res.ResultingState);
                if (res.Success)
                {
                    okCount++;
                    appliedDefs.Add(item.Definition);
                    if (item.Definition.RequiresRestart) _markNeedsRestart();
                }
            }
            RecountApplied();
            if (appliedDefs.Count > 0)
            {
                await _componentRestart.RestartForTweaksAsync(appliedDefs);
            }
            _showSnackbar(L($"FLBTWEAKS: применено безопасных твиков: {okCount}/{targets.Count}.", $"FLBTWEAKS: applied {okCount}/{targets.Count} safe tweaks."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar($"FLBTWEAKS: {ex.Message}", null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RevertVisibleAsync()
    {
        if (IsBusy) return;
        var targets = FilteredItems.Where(i => i.IsApplied).ToList();
        if (targets.Count == 0)
        {
            _showSnackbar(L("В этом разделе нет применённых твиков для отката.", "No applied tweaks to revert in this section."), null, null);
            return;
        }

        IsBusy = true;
        try
        {
            var revertedDefs = new List<TweakDefinition>();
            var okCount = 0;
            foreach (var item in targets)
            {
                var res = await _engine.RevertAsync(item.Definition);
                item.SyncStateSilent(res.ResultingState);
                if (res.Success)
                {
                    okCount++;
                    revertedDefs.Add(item.Definition);
                    if (item.Definition.RequiresRestart) _markNeedsRestart();
                }
            }
            RecountApplied();
            if (revertedDefs.Count > 0)
            {
                await _componentRestart.RestartForTweaksAsync(revertedDefs);
            }
            _showSnackbar(L($"FLBTWEAKS: откачено твиков: {okCount}/{targets.Count}.", $"FLBTWEAKS: reverted {okCount}/{targets.Count} tweaks."), null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar($"FLBTWEAKS: {ex.Message}", null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task HandleToggleAsync(FlbTweakItemViewModel item, bool enable)
    {
        if (item.IsBusy) return;
        item.IsBusy = true;
        try
        {
            var res = enable
                ? await _engine.ApplyAsync(item.Definition)
                : await _engine.RevertAsync(item.Definition);
            item.SyncStateSilent(res.ResultingState);
            RecountApplied();

            if (res.Success)
            {
                if (item.Definition.RequiresRestart) _markNeedsRestart();
                await _componentRestart.RestartForTweaksAsync([item.Definition]);
                _showSnackbar(enable
                    ? L($"Применён: {item.Title}", $"Applied: {item.Title}")
                    : L($"Откачен: {item.Title}", $"Reverted: {item.Title}"), null, null);
            }
            else
            {
                _showSnackbar(string.IsNullOrWhiteSpace(res.Message) ? L("Не удалось выполнить твик.", "Tweak execution failed.") : res.Message, null, null);
            }
        }
        catch (Exception ex)
        {
            item.SyncStateSilent(item.State);
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            item.IsBusy = false;
        }
    }

    private Task HandleRevertAsync(FlbTweakItemViewModel item) => HandleToggleAsync(item, false);

    private void ApplyFilter()
    {
        var q = (SearchQuery ?? string.Empty).Trim();
        var list = new List<FlbTweakItemViewModel>(_allItems.Count);
        foreach (var item in _allItems)
        {
            if (SelectedSubsection.HasValue && item.Subsection != SelectedSubsection.Value) continue;
            if (!string.IsNullOrEmpty(q)
                && !item.Title.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !item.Description.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !item.SourceFile.Contains(q, StringComparison.OrdinalIgnoreCase)
                && !item.Id.Contains(q, StringComparison.OrdinalIgnoreCase))
                continue;
            list.Add(item);
        }
        FilteredItems.ReplaceAll(list);
    }

    private void RecountApplied() => AppliedCount = _allItems.Count(i => i.IsApplied);

    public void RefreshLocalizedText()
    {
        foreach (var item in _allItems)
        {
            item.NotifyLocalizedChanged();
        }
    }
}
