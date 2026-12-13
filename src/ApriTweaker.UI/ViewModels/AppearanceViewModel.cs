using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Media;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public sealed partial class SeedPresetViewModel : ObservableObject
{
    public M3SeedPreset Preset { get; }
    public string Id => Preset.Id;
    public string Name => Preset.Name;
    public Color Color => Preset.SeedColor;

    [ObservableProperty]
    private bool _isSelected;

    public SeedPresetViewModel(M3SeedPreset preset)
    {
        Preset = preset;
    }
}

public sealed partial class AppearanceViewModel : ObservableObject
{
    public static readonly string CurrentAppVersion =
        typeof(AppearanceViewModel).Assembly.GetName().Version?.ToString(3) ?? "5.5.0";

    private readonly M3ThemeService _themeService;
    private readonly Action<string> _notify;
    private readonly IUpdateCheckService? _updateChecker;
    private bool _suppressThemeAutoApply;

    [ObservableProperty]
    private bool _isDarkMode;

    [ObservableProperty]
    private bool _useWindowsAccent;

    [ObservableProperty]
    private Color _activeSeedColor;

    [ObservableProperty]
    private string _customHexInput = "#6750A4";

    [ObservableProperty]
    private bool _compactCards;

    [ObservableProperty]
    private string _selectedLanguage = "ru";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCheckUpdates))]
    private bool _isCheckingUpdates;

    [ObservableProperty]
    private string _updateStatusText = string.Empty;

    [ObservableProperty]
    private string _updateReleaseNotes = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdateReleaseUrl))]
    private string _updateReleaseUrl = string.Empty;

    public bool CanCheckUpdates => !IsCheckingUpdates;
    public bool HasUpdateReleaseUrl => !string.IsNullOrWhiteSpace(UpdateReleaseUrl);
    public bool HasUpdateReleaseNotes => !string.IsNullOrWhiteSpace(UpdateReleaseNotes);
    public string AppTitleDisplay => AppLocalization.Pick(
        $"ApriTweaker v{CurrentAppVersion} — Набор настроек Windows (Material Design 3)",
        $"ApriTweaker v{CurrentAppVersion} — Material Design 3 Windows Suite");

    public ObservableCollection<SeedPresetViewModel> SeedPresets { get; } = [];

    public AppearanceViewModel(
        M3ThemeService themeService,
        Action<string> notify,
        IUpdateCheckService? updateChecker = null)
    {
        _themeService = themeService;
        _notify = notify;
        _updateChecker = updateChecker;

        var prefs = themeService.CurrentPreferences;
        _isDarkMode = prefs.IsDark;
        _useWindowsAccent = prefs.UseWindowsAccent;
        _compactCards = prefs.CompactCards;
        _selectedLanguage = string.Equals(prefs.Language, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
        _activeSeedColor = themeService.CurrentPalette.SeedColor;
        _customHexInput = $"#{_activeSeedColor.R:X2}{_activeSeedColor.G:X2}{_activeSeedColor.B:X2}";

        foreach (var preset in MaterialDesign3ColorGenerator.Presets)
        {
            var vm = new SeedPresetViewModel(preset)
            {
                IsSelected = !prefs.UseWindowsAccent && preset.SeedColor == _activeSeedColor
            };
            SeedPresets.Add(vm);
        }
    }

    partial void OnIsDarkModeChanged(bool value)
    {
        if (!_suppressThemeAutoApply) ApplyTheme();
    }

    partial void OnUseWindowsAccentChanged(bool value)
    {
        if (!_suppressThemeAutoApply) ApplyTheme();
    }

    partial void OnCompactCardsChanged(bool value) => _themeService.SetCompactCards(value);

    [RelayCommand]
    private void SelectPreset(SeedPresetViewModel? preset)
    {
        if (preset is null) return;
        var msg = AppLocalization.CurrentLanguage == "en"
            ? $"Applied palette \"{preset.Name}\""
            : $"Применена палитра «{preset.Name}»";
        SetCustomSeedAndApply(preset.Color, msg);
    }

    [RelayCommand]
    private void ApplyCustomHex()
    {
        var raw = (CustomHexInput ?? string.Empty).Trim();
        if (!raw.StartsWith('#')) raw = "#" + raw;
        try
        {
            if (ColorConverter.ConvertFromString(raw) is Color parsed)
            {
                var msg = AppLocalization.CurrentLanguage == "en"
                    ? $"Applied custom accent #{parsed.R:X2}{parsed.G:X2}{parsed.B:X2}"
                    : $"Применён пользовательский акцент #{parsed.R:X2}{parsed.G:X2}{parsed.B:X2}";
                SetCustomSeedAndApply(parsed, msg);
                return;
            }
        }
        catch
        {
            // Invalid color string handled below.
        }
        _notify(AppLocalization.CurrentLanguage == "en"
            ? "Invalid HEX color code (expected #RRGGBB)."
            : "Некорректный HEX-код цвета (используйте формат #RRGGBB).");
    }

    private void SetCustomSeedAndApply(Color seedColor, string message)
    {
        _suppressThemeAutoApply = true;
        try
        {
            UseWindowsAccent = false;
            ActiveSeedColor = seedColor;
            CustomHexInput = $"#{seedColor.R:X2}{seedColor.G:X2}{seedColor.B:X2}";
        }
        finally
        {
            _suppressThemeAutoApply = false;
        }
        ApplyTheme();
        _notify(message);
    }

    [RelayCommand]
    private void ToggleDarkMode()
    {
        IsDarkMode = !IsDarkMode;
    }

    [RelayCommand]
    private void SetLanguage(string? languageCode)
    {
        var normalized = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
        SelectedLanguage = normalized;
        _themeService.SetLanguage(normalized, System.Windows.Application.Current?.Resources);
        OnPropertyChanged(nameof(AppTitleDisplay));
        _notify(normalized == "en" ? "Interface language switched to English." : "Язык интерфейса переключён на русский.");
    }

    partial void OnUpdateReleaseNotesChanged(string value) => OnPropertyChanged(nameof(HasUpdateReleaseNotes));

    [RelayCommand]
    private async Task CheckUpdatesAsync()
    {
        if (IsCheckingUpdates) return;
        var isEn = AppLocalization.CurrentLanguage == "en";

        if (ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild)
        {
            UpdateStatusText = isEn
                ? $"Updates are managed automatically by Microsoft Store (v{CurrentAppVersion})."
                : $"Обновления управляются автоматически через Microsoft Store (v{CurrentAppVersion}).";
            return;
        }

        if (_updateChecker is null)
        {
            UpdateStatusText = isEn
                ? "Update service is unavailable."
                : "Сервис проверки обновлений недоступен.";
            return;
        }

        IsCheckingUpdates = true;
        UpdateReleaseNotes = string.Empty;
        UpdateReleaseUrl = string.Empty;
        UpdateStatusText = isEn ? "Checking GitHub Releases..." : "Проверка обновлений на GitHub Releases...";

        try
        {
            var info = await _updateChecker.CheckLatestReleaseAsync(CurrentAppVersion);
            if (info.IsUpdateAvailable)
            {
                UpdateStatusText = isEn
                    ? $"New version v{info.LatestVersion} available (current: v{CurrentAppVersion})."
                    : $"Доступна новая версия v{info.LatestVersion} (текущая: v{CurrentAppVersion}).";
                UpdateReleaseNotes = info.ReleaseNotes;
                UpdateReleaseUrl = info.ReleaseUrl;
                _notify(UpdateStatusText);
            }
            else if (string.IsNullOrWhiteSpace(info.ReleaseUrl))
            {
                UpdateStatusText = isEn
                    ? $"No public GitHub releases found yet (local build v{CurrentAppVersion})."
                    : $"Публичные релизы на GitHub пока не найдены (локальная сборка v{CurrentAppVersion}).";
            }
            else
            {
                UpdateStatusText = isEn
                    ? $"You are up to date (v{CurrentAppVersion})."
                    : $"У вас установлена актуальная версия (v{CurrentAppVersion}).";
                UpdateReleaseUrl = info.ReleaseUrl;
            }
        }
        catch (Exception ex)
        {
            UpdateStatusText = isEn
                ? $"Update check failed: {ex.Message}"
                : $"Ошибка проверки обновлений: {ex.Message}";
            _notify(UpdateStatusText);
        }
        finally
        {
            IsCheckingUpdates = false;
        }
    }

    [RelayCommand]
    private void OpenUpdateRelease()
    {
        if (!ApriTweaker.Core.Services.SecurityGuard.IsAllowedReleaseUrl(UpdateReleaseUrl)) return;
        try
        {
            using var _ = Process.Start(new ProcessStartInfo(UpdateReleaseUrl) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _notify(ex.Message);
        }
    }

    private void ApplyTheme()
    {
        var resources = System.Windows.Application.Current?.Resources;
        if (resources is null) return;

        var seed = UseWindowsAccent ? _themeService.ReadWindowsAccentColor() : ActiveSeedColor;
        ActiveSeedColor = seed;
        CustomHexInput = $"#{seed.R:X2}{seed.G:X2}{seed.B:X2}";
        _themeService.SetTheme(IsDarkMode, seed, UseWindowsAccent, resources);

        foreach (var p in SeedPresets)
        {
            p.IsSelected = !UseWindowsAccent && p.Color == seed;
        }
    }
}
