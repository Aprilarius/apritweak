using ApriTweaker.Catalog;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public sealed partial class TweakChoiceOptionViewModel : ObservableObject
{
    public object Value { get; }
    private readonly string _labelRu;
    private readonly string _labelEn;

    public string Label => AppLocalization.Pick(_labelRu, _labelEn);

    public TweakChoiceOptionViewModel(TweakChoiceOption option)
    {
        Value = option.Value;
        _labelRu = option.LabelRu;
        _labelEn = option.LabelEn;
    }

    public void RefreshLabel() => OnPropertyChanged(nameof(Label));
    public override string ToString() => Label;
}

public partial class TweakItemViewModel : ObservableObject
{
    private readonly Func<TweakItemViewModel, bool, Task> _onToggleRequested;
    private readonly Func<TweakItemViewModel, Task> _onRevertRequested;
    private readonly Action<TweakItemViewModel>? _onFavoriteChanged;
    private readonly Func<TweakItemViewModel, object, Task>? _onChoiceRequested;
    private readonly string _targetsJoined;
    private readonly string _hoverTargetsPreview;
    private bool _suppressChoiceCallback;

    public TweakDefinition Definition { get; }

    public string Id => Definition.Id;
    public string Title => CatalogLocalization.GetTweakText(Definition, AppLocalization.CurrentLanguage).Title;
    public string Description => CatalogLocalization.GetTweakText(Definition, AppLocalization.CurrentLanguage).Description;
    public string Subcategory => CatalogLocalization.GetTweakText(Definition, AppLocalization.CurrentLanguage).Subcategory;
    public TweakCategory Category => Definition.Category;
    public TweakRiskLevel RiskLevel => Definition.RiskLevel;
    public bool RequiresAdmin => Definition.RequiresAdmin;
    public bool RequiresRestart => Definition.RequiresRestart;
    public bool RequiresExplorerRestart => Definition.RequiresExplorerRestart;
    public bool HasChoices => Definition.HasChoices;
    public IReadOnlyList<TweakChoiceOptionViewModel> ChoiceOptions { get; }

    [ObservableProperty]
    private TweakChoiceOptionViewModel? _selectedChoice;

    partial void OnSelectedChoiceChanged(TweakChoiceOptionViewModel? oldValue, TweakChoiceOptionViewModel? newValue)
    {
        if (_suppressChoiceCallback)
        {
            return;
        }

        if (newValue is null || _onChoiceRequested is null || IsBusy || !IsSupported)
        {
            _suppressChoiceCallback = true;
            try
            {
                SelectedChoice = oldValue;
            }
            finally
            {
                _suppressChoiceCallback = false;
            }
            return;
        }

        _ = RunChoiceSafeAsync(newValue.Value, oldValue);
    }

    private async Task RunChoiceSafeAsync(object chosenValue, TweakChoiceOptionViewModel? previousChoice)
    {
        try
        {
            if (_onChoiceRequested is not null)
            {
                await _onChoiceRequested(this, chosenValue);
            }
        }
        catch (Exception ex)
        {
            StatusMessage = ex.Message;
            _suppressChoiceCallback = true;
            try
            {
                SelectedChoice = previousChoice;
            }
            finally
            {
                _suppressChoiceCallback = false;
            }
        }
    }

    public string DetailsText
    {
        get
        {
            var loc = CatalogLocalization.GetTweakText(Definition, AppLocalization.CurrentLanguage);
            return !string.IsNullOrWhiteSpace(loc.Details) ? loc.Details : (Definition.Details ?? string.Empty);
        }
    }

    public bool HasDetails => !string.IsNullOrWhiteSpace(DetailsText);

    public string HoverTargetsText => _hoverTargetsPreview;

    public string HoverRiskExplanation => RiskLevel switch
    {
        TweakRiskLevel.Safe => AppLocalization.Pick(
            "Безопасный твик: не затрагивает стабильность ОС и полностью обратим.",
            "Safe tweak: does not affect OS stability and is 100% reversible."),
        TweakRiskLevel.Moderate => AppLocalization.Pick(
            "Умеренный риск: меняет системные политики или службы; рекомендуется проверить перед применением.",
            "Moderate risk: modifies system policies or services; review before applying."),
        TweakRiskLevel.Advanced => AppLocalization.Pick(
            "Продвинутый уровень: влияет на системное поведение или защитные политики.",
            "Advanced level: affects system behavior or security policies."),
        TweakRiskLevel.Expert => AppLocalization.Pick(
            "Экспертный уровень: глубокие изменения ядра/безопасности — используйте осознанно.",
            "Expert level: deep kernel/security changes — apply with caution."),
        _ => string.Empty
    };

    public string HoverImpactSummary
    {
        get
        {
            var parts = new List<string>(4)
            {
                RequiresAdmin
                    ? AppLocalization.Pick("Требуются права Admin", "Admin required")
                    : AppLocalization.Pick("Без прав Admin", "Standard user")
            };
            if (RequiresRestart)
                parts.Add(AppLocalization.Pick("Перезагрузка ПК", "PC restart required"));
            else if (RequiresExplorerRestart)
                parts.Add(AppLocalization.Pick("Перезапуск Проводника", "Explorer restart"));
            else
                parts.Add(AppLocalization.Pick("Применяется сразу", "Instant effect"));

            parts.Add(AppLocalization.Pick("Обратимо (JSON-бэкап)", "Reversible (JSON backup)"));
            return string.Join(" · ", parts);
        }
    }

    public string TechnicalTargetsSummary
    {
        get
        {
            var prefix = AppLocalization.Pick("Операции:", "Operations:");
            var details = DetailsText;
            var extra = string.IsNullOrWhiteSpace(details) ? string.Empty : $"{details}\n";
            return $"{extra}{prefix}\n• {_targetsJoined}";
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsApplied))]
    [NotifyPropertyChangedFor(nameof(IsSupported))]
    [NotifyPropertyChangedFor(nameof(CanRevert))]
    [NotifyPropertyChangedFor(nameof(CanToggle))]
    private TweakState _state = TweakState.Unknown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanToggle))]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isExpanded;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FavoriteGlyph))]
    private bool _isFavorite;

    public string FavoriteGlyph => IsFavorite ? "\uE735" : "\uE734";

    public bool IsApplied => State == TweakState.Applied;
    public bool IsSupported => State != TweakState.Unsupported;
    public bool CanToggle => IsSupported && !IsBusy;
    public bool CanRevert => State is TweakState.Applied or TweakState.Custom;

    public void NotifyStateRefreshed()
    {
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(Subcategory));
        OnPropertyChanged(nameof(Category));
        OnPropertyChanged(nameof(RiskLevel));
        OnPropertyChanged(nameof(State));
        OnPropertyChanged(nameof(DetailsText));
        OnPropertyChanged(nameof(HasDetails));
        OnPropertyChanged(nameof(HoverRiskExplanation));
        OnPropertyChanged(nameof(HoverImpactSummary));
        OnPropertyChanged(nameof(TechnicalTargetsSummary));
        foreach (var ch in ChoiceOptions) ch.RefreshLabel();
        OnPropertyChanged(nameof(IsApplied));
        OnPropertyChanged(nameof(CanRevert));
        OnPropertyChanged(nameof(IsSupported));
        OnPropertyChanged(nameof(CanToggle));
    }

    public void SyncSelectedChoice(object? currentValue)
    {
        if (!HasChoices) return;

        _suppressChoiceCallback = true;
        try
        {
            var matched = currentValue is null
                ? null
                : ChoiceOptions.FirstOrDefault(c =>
                    string.Equals(
                        Convert.ToString(c.Value, System.Globalization.CultureInfo.InvariantCulture),
                        Convert.ToString(currentValue, System.Globalization.CultureInfo.InvariantCulture),
                        StringComparison.OrdinalIgnoreCase));
            SelectedChoice = matched;
        }
        finally
        {
            _suppressChoiceCallback = false;
        }
    }

    public TweakItemViewModel(
        TweakDefinition definition,
        Func<TweakItemViewModel, bool, Task> onToggleRequested,
        Func<TweakItemViewModel, Task> onRevertRequested,
        Action<TweakItemViewModel>? onFavoriteChanged = null,
        Func<TweakItemViewModel, object, Task>? onChoiceRequested = null)
    {
        Definition = definition;
        _onToggleRequested = onToggleRequested;
        _onRevertRequested = onRevertRequested;
        _onFavoriteChanged = onFavoriteChanged;
        _onChoiceRequested = onChoiceRequested;
        ChoiceOptions = definition.Choices.Select(c => new TweakChoiceOptionViewModel(c)).ToList();

        var targets = definition.Operations.Select(op => op.DescribeTarget()).ToList();
        _targetsJoined = string.Join("\n• ", targets);
        _hoverTargetsPreview = targets.Count <= 5
            ? "• " + _targetsJoined
            : "• " + string.Join("\n• ", targets.Take(5)) + $"\n… (+{targets.Count - 5})";
    }

    public bool MatchesQuery(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        return Title.Contains(query, StringComparison.OrdinalIgnoreCase)
            || Description.Contains(query, StringComparison.OrdinalIgnoreCase)
            || Subcategory.Contains(query, StringComparison.OrdinalIgnoreCase)
            || Definition.Title.Contains(query, StringComparison.OrdinalIgnoreCase)
            || Definition.Description.Contains(query, StringComparison.OrdinalIgnoreCase)
            || Id.Contains(query, StringComparison.OrdinalIgnoreCase)
            || _targetsJoined.Contains(query, StringComparison.OrdinalIgnoreCase)
            || DetailsText.Contains(query, StringComparison.OrdinalIgnoreCase)
            || Definition.Tags.Any(t => t.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    [RelayCommand]
    private async Task ToggleAsync(bool? targetApplied)
    {
        if (IsBusy || !IsSupported) return;
        var apply = targetApplied ?? !IsApplied;
        await _onToggleRequested(this, apply);
    }

    [RelayCommand]
    private async Task RevertAsync()
    {
        if (IsBusy) return;
        await _onRevertRequested(this);
    }

    [RelayCommand]
    private void ToggleDetails() => IsExpanded = !IsExpanded;

    [RelayCommand]
    private void ToggleFavorite()
    {
        IsFavorite = !IsFavorite;
        _onFavoriteChanged?.Invoke(this);
    }
}
