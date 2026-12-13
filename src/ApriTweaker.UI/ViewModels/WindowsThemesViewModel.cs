using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.UI.Services;
using ApriTweaker.UI.Theme;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ApriTweaker.UI.ViewModels;

public enum WindowsThemesTab
{
    Manager,
    Studio
}

public sealed partial class WindowsThemesViewModel : ObservableObject
{
    private readonly IWindowsThemeService _themeService;
    private readonly IRestorePointService _restorePoints;
    private readonly IFileDialogService _fileDialogs;
    private readonly Action<string, string?, Action?> _showSnackbar;

    public bool IsFullEdition => !AppBuildInfo.IsStoreBuild;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsManagerTab))]
    [NotifyPropertyChangedFor(nameof(IsStudioTab))]
    private WindowsThemesTab _activeTab = WindowsThemesTab.Manager;

    public bool IsManagerTab => ActiveTab == WindowsThemesTab.Manager;
    public bool IsStudioTab => ActiveTab == WindowsThemesTab.Studio;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    // --- SecureUxTheme Status ---
    [ObservableProperty]
    private SecureUxThemeStatus? _secureUxStatus;

    [ObservableProperty]
    private string _secureUxBadgeText = "—";

    [ObservableProperty]
    private string _secureUxDescription = string.Empty;

    [ObservableProperty]
    private bool _isSecureUxActive;

    // --- Theme Library ---
    public BulkObservableCollection<WindowsThemeInfo> InstalledThemes { get; } = [];
    public BulkObservableCollection<VisualStyleOption> VisualStyles { get; } = [];
    public BulkObservableCollection<string> CursorSchemes { get; } = [];

    public IReadOnlyList<string> WallpaperStyles { get; } = ["Fill", "Fit", "Stretch", "Center", "Tile"];
    public IReadOnlyList<string> SoundSchemes { get; } = ["Default", "None"];
    public IReadOnlyList<string> AccentPresets { get; } =
        ["#6750A4", "#00639B", "#006C51", "#B3261E", "#984061", "#7C5800", "#1E88E5", "#2E7D32"];

    // --- Theme Studio Draft ---
    [ObservableProperty]
    private string _studioName = "My Apri Theme";

    [ObservableProperty]
    private string _studioAuthor = Environment.UserName;

    [ObservableProperty]
    private VisualStyleOption? _selectedVisualStyle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewTaskbarBrush))]
    [NotifyPropertyChangedFor(nameof(PreviewTaskbarTextBrush))]
    private bool _studioDarkSystem = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewWindowBrush))]
    [NotifyPropertyChangedFor(nameof(PreviewWindowTextBrush))]
    private bool _studioDarkApps = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewAccentBrush))]
    [NotifyPropertyChangedFor(nameof(PreviewTitlebarBrush))]
    private string _studioAccentHex = "#6750A4";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewTitlebarBrush))]
    [NotifyPropertyChangedFor(nameof(PreviewTitlebarTextBrush))]
    private bool _studioAccentOnTitlebar = true;

    [ObservableProperty]
    private bool _studioEnableTransparency = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStudioWallpaper))]
    private string _studioWallpaperPath = string.Empty;

    [ObservableProperty]
    private string _studioWallpaperStyle = "Fill";

    [ObservableProperty]
    private string _studioCursorScheme = "Windows Default";

    [ObservableProperty]
    private string _studioSoundScheme = "Default";

    public bool HasStudioWallpaper => !string.IsNullOrWhiteSpace(StudioWallpaperPath) && File.Exists(StudioWallpaperPath);

    // --- Live Preview Computed Brushes (frozen for zero WPF resource churn) ---
    public Brush PreviewAccentBrush => CreateFrozenBrush(StudioAccentHex, Color.FromRgb(0x67, 0x50, 0xA4));
    public Brush PreviewTaskbarBrush => CreateFrozenBrush(StudioDarkSystem ? Color.FromRgb(0x1C, 0x1B, 0x22) : Color.FromRgb(0xEE, 0xF1, 0xF6));
    public Brush PreviewTaskbarTextBrush => CreateFrozenBrush(StudioDarkSystem ? Colors.White : Color.FromRgb(0x1E, 0x1E, 0x24));
    public Brush PreviewWindowBrush => CreateFrozenBrush(StudioDarkApps ? Color.FromRgb(0x25, 0x24, 0x2D) : Colors.White);
    public Brush PreviewWindowTextBrush => CreateFrozenBrush(StudioDarkApps ? Color.FromRgb(0xEB, 0xE8, 0xF2) : Color.FromRgb(0x1D, 0x1B, 0x20));
    public Brush PreviewTitlebarBrush => StudioAccentOnTitlebar ? PreviewAccentBrush : PreviewWindowBrush;
    public Brush PreviewTitlebarTextBrush => StudioAccentOnTitlebar ? Brushes.White : PreviewWindowTextBrush;

    public WindowsThemesViewModel(
        IWindowsThemeService themeService,
        IRestorePointService restorePoints,
        IFileDialogService fileDialogs,
        Action<string, string?, Action?> showSnackbar)
    {
        _themeService = themeService;
        _restorePoints = restorePoints;
        _fileDialogs = fileDialogs;
        _showSnackbar = showSnackbar;
    }

    private static string L(string ru, string en) => AppLocalization.Pick(ru, en);

    [RelayCommand]
    private void SelectTab(string? tabName)
    {
        ActiveTab = string.Equals(tabName, "Studio", StringComparison.OrdinalIgnoreCase)
            ? WindowsThemesTab.Studio
            : WindowsThemesTab.Manager;
    }

    [RelayCommand]
    public async Task RefreshAllAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var uxTask = _themeService.GetSecureUxThemeStatusAsync();
            var themesTask = _themeService.GetInstalledThemesAsync();
            var stylesTask = _themeService.GetAvailableVisualStylesAsync();
            var cursorsTask = _themeService.GetCursorSchemesAsync();

            await Task.WhenAll(uxTask, themesTask, stylesTask, cursorsTask);

            SecureUxStatus = await uxTask;
            UpdateSecureUxLocalizedText();

            InstalledThemes.ReplaceAll(await themesTask);
            var styles = await stylesTask;
            VisualStyles.ReplaceAll(styles);
            if (SelectedVisualStyle is null && styles.Count > 0)
            {
                SelectedVisualStyle = styles[0];
            }

            var cursors = await cursorsTask;
            CursorSchemes.ReplaceAll(cursors);
            if (string.IsNullOrWhiteSpace(StudioCursorScheme) && cursors.Count > 0)
            {
                StudioCursorScheme = cursors[0];
            }
        }
        catch (Exception ex)
        {
            _showSnackbar($"{L("Темы Windows", "Windows Themes")}: {ex.Message}", null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task InstallOrOpenSecureUxThemeAsync()
    {
        if (IsBusy || !IsFullEdition) return;
        IsBusy = true;
        try
        {
            _showSnackbar(L("Подготовка SecureUxTheme...", "Preparing SecureUxTheme..."), null, null);
            var (ok, msg) = await _themeService.DownloadAndLaunchSecureUxThemeAsync();
            _showSnackbar(msg, null, null);
            if (ok)
            {
                SecureUxStatus = await _themeService.GetSecureUxThemeStatusAsync();
                UpdateSecureUxLocalizedText();
            }
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateRestorePointBeforePatchAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _restorePoints.CreateRestorePointAsync("ApriTweaker Before SecureUxTheme");
            _showSnackbar(ok
                ? L("Точка восстановления Windows создана.", "Windows Restore Point created.")
                : msg, null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ImportThemeAsync()
    {
        if (IsBusy) return;
        var path = _fileDialogs.PickThemePackagePath();
        if (string.IsNullOrWhiteSpace(path)) return;

        IsBusy = true;
        try
        {
            var (ok, msg) = await _themeService.ImportThemePackageAsync(path);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var themes = await _themeService.GetInstalledThemesAsync();
                InstalledThemes.ReplaceAll(themes);
                var styles = await _themeService.GetAvailableVisualStylesAsync();
                VisualStyles.ReplaceAll(styles);
            }
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ApplyThemeAsync(WindowsThemeInfo? theme)
    {
        if (theme is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _themeService.ApplyThemeAsync(theme.FilePath);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var themes = await _themeService.GetInstalledThemesAsync();
                InstalledThemes.ReplaceAll(themes);
            }
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ResetDefaultThemeAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _themeService.ResetToDefaultThemeAsync(dark: true);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var themes = await _themeService.GetInstalledThemesAsync();
                InstalledThemes.ReplaceAll(themes);
            }
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task DeleteThemeAsync(WindowsThemeInfo? theme)
    {
        if (theme is null || IsBusy || theme.IsSystemTheme) return;
        IsBusy = true;
        try
        {
            var (ok, msg) = await _themeService.DeleteCustomThemeAsync(theme);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var themes = await _themeService.GetInstalledThemesAsync();
                InstalledThemes.ReplaceAll(themes);
            }
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void PickStudioAccent(string? hex)
    {
        if (!string.IsNullOrWhiteSpace(hex))
        {
            StudioAccentHex = hex;
        }
    }

    [RelayCommand]
    private void PickStudioWallpaper()
    {
        var path = _fileDialogs.PickImagePath();
        if (!string.IsNullOrWhiteSpace(path))
        {
            StudioWallpaperPath = path;
        }
    }

    [RelayCommand]
    private async Task ExtractAccentFromWallpaperAsync()
    {
        if (!HasStudioWallpaper)
        {
            _showSnackbar(L("Сначала выберите изображение обоев.", "Select a wallpaper image first."), null, null);
            return;
        }

        try
        {
            var path = StudioWallpaperPath;
            var hex = await Task.Run(() => SampleAverageColorHex(path));
            if (!string.IsNullOrWhiteSpace(hex))
            {
                StudioAccentHex = hex;
                _showSnackbar(L($"Акцент подобран из обоев: {hex}", $"Accent extracted from wallpaper: {hex}"), null, null);
            }
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
    }

    [RelayCommand]
    private async Task SaveAndApplyStudioThemeAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var draft = BuildDraft();
            var (ok, msg, _) = await _themeService.BuildAndSaveCustomThemeAsync(draft, applyImmediately: true);
            _showSnackbar(msg, null, null);
            if (ok)
            {
                var themes = await _themeService.GetInstalledThemesAsync();
                InstalledThemes.ReplaceAll(themes);
            }
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportStudioThemeZipAsync()
    {
        if (IsBusy) return;
        var defaultName = $"{(string.IsNullOrWhiteSpace(StudioName) ? "ApriTheme" : StudioName.Trim())}.zip";
        var outputPath = _fileDialogs.PickSaveZipPath(defaultName);
        if (string.IsNullOrWhiteSpace(outputPath)) return;

        IsBusy = true;
        try
        {
            var draft = BuildDraft();
            var (_, msg) = await _themeService.ExportCustomThemeZipAsync(draft, outputPath);
            _showSnackbar(msg, null, null);
        }
        catch (Exception ex)
        {
            _showSnackbar(ex.Message, null, null);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void RefreshLocalizedText()
    {
        UpdateSecureUxLocalizedText();
    }

    private ThemeStudioDraft BuildDraft() => new(
        Name: StudioName,
        Author: StudioAuthor,
        BaseVisualStylePath: SelectedVisualStyle?.FilePath ?? @"%ResourceDir%\Themes\Aero\Aero.msstyles",
        IsDarkSystem: StudioDarkSystem,
        IsDarkApps: StudioDarkApps,
        AccentHex: StudioAccentHex,
        AccentOnTitlebar: StudioAccentOnTitlebar,
        EnableTransparency: StudioEnableTransparency,
        WallpaperPath: StudioWallpaperPath,
        WallpaperStyle: StudioWallpaperStyle,
        CursorScheme: StudioCursorScheme,
        SoundScheme: StudioSoundScheme);

    private void UpdateSecureUxLocalizedText()
    {
        if (SecureUxStatus is null) return;
        IsSecureUxActive = SecureUxStatus.IsInstalled;
        SecureUxBadgeText = !SecureUxStatus.IsSupportedInEdition
            ? L("Store Edition", "Store Edition")
            : SecureUxStatus.IsInstalled
                ? L("АКТИВЕН", "ACTIVE")
                : L("НЕ УСТАНОВЛЕН", "NOT INSTALLED");
        SecureUxDescription = L(SecureUxStatus.StatusDetailRu, SecureUxStatus.StatusDetailEn);
    }

    private static Brush CreateFrozenBrush(Color color)
    {
        var b = new SolidColorBrush(color);
        b.Freeze();
        return b;
    }

    private static Brush CreateFrozenBrush(string? hex, Color fallback)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(hex) && ColorConverter.ConvertFromString(hex.Trim()) is Color c)
                return CreateFrozenBrush(c);
        }
        catch { }
        return CreateFrozenBrush(fallback);
    }

    private static string SampleAverageColorHex(string imagePath)
    {
        using var fs = File.OpenRead(imagePath);
        var decoder = BitmapDecoder.Create(fs, BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        var scaled = new TransformedBitmap(frame, new ScaleTransform(32.0 / Math.Max(1, frame.PixelWidth), 32.0 / Math.Max(1, frame.PixelHeight)));
        var converted = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);

        int w = converted.PixelWidth;
        int h = converted.PixelHeight;
        var pixels = new byte[w * h * 4];
        converted.CopyPixels(pixels, w * 4, 0);

        long rSum = 0, gSum = 0, bSum = 0, count = 0;
        for (int i = 0; i < pixels.Length; i += 4)
        {
            byte b = pixels[i], g = pixels[i + 1], r = pixels[i + 2];
            int lum = (r * 3 + g * 6 + b) / 10;
            if (lum < 25 || lum > 235) continue;
            rSum += r; gSum += g; bSum += b; count++;
        }

        if (count == 0) return "#6750A4";
        return $"#{(byte)(rSum / count):X2}{(byte)(gSum / count):X2}{(byte)(bSum / count):X2}";
    }
}
