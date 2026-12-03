using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;

namespace ApriTweaker.UI.Theme;

public sealed class ThemePreferences
{
    public bool IsDark { get; set; } = true;
    public bool UseWindowsAccent { get; set; }
    public string SeedHex { get; set; } = "#6750A4";
    public bool CompactCards { get; set; }
    public string Language { get; set; } = "ru";
}

public sealed class M3ThemeService
{
    private readonly IRegistryAccessor _registry;
    private readonly string _settingsPath;

    public ThemePreferences CurrentPreferences { get; private set; } = new();
    public MaterialThemePalette CurrentPalette { get; private set; }

    public event Action<MaterialThemePalette>? PaletteChanged;

    public M3ThemeService(IRegistryAccessor registry, string? rootDir = null)
    {
        _registry = registry;
        _settingsPath = Path.Combine(rootDir ?? AppDataPaths.GetRootDirectory(), "theme-settings.json");
        CurrentPreferences = LoadPreferences();
        CurrentPalette = BuildPalette(CurrentPreferences);
    }

    public void ApplyToApplication(ResourceDictionary resources)
    {
        CurrentPalette = BuildPalette(CurrentPreferences);
        ApplyPaletteTokens(resources, CurrentPalette);
        if (!string.Equals(AppLocalization.CurrentLanguage, CurrentPreferences.Language, StringComparison.OrdinalIgnoreCase))
        {
            AppLocalization.ApplyLanguage(CurrentPreferences.Language, resources);
        }
        PaletteChanged?.Invoke(CurrentPalette);
    }

    public void SetTheme(bool isDark, Color seedColor, bool useWindowsAccent, ResourceDictionary resources, bool? compactCards = null)
    {
        CurrentPreferences = new ThemePreferences
        {
            IsDark = isDark,
            UseWindowsAccent = useWindowsAccent,
            SeedHex = $"#{seedColor.R:X2}{seedColor.G:X2}{seedColor.B:X2}",
            CompactCards = compactCards ?? CurrentPreferences.CompactCards,
            Language = CurrentPreferences.Language
        };

        SavePreferences(CurrentPreferences);
        ApplyToApplication(resources);
    }

    public void SetCompactCards(bool compactCards)
    {
        CurrentPreferences.CompactCards = compactCards;
        SavePreferences(CurrentPreferences);
    }

    public void SetLanguage(string languageCode, ResourceDictionary? resources = null)
    {
        var normalized = string.Equals(languageCode, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "ru";
        CurrentPreferences.Language = normalized;
        SavePreferences(CurrentPreferences);
        AppLocalization.ApplyLanguage(normalized, resources);
    }

    public Color ReadWindowsAccentColor()
    {
        var read = _registry.ReadValue(
            RegistryHiveKind.CurrentUser,
            RegistryBitness.Registry64,
            @"Software\Microsoft\Windows\DWM",
            "AccentColor");

        if (read.Exists && read.Value is not null)
        {
            try
            {
                var abgr = unchecked((uint)Convert.ToInt32(read.Value, System.Globalization.CultureInfo.InvariantCulture));
                var r = (byte)(abgr & 0xFF);
                var g = (byte)((abgr >> 8) & 0xFF);
                var b = (byte)((abgr >> 16) & 0xFF);
                return Color.FromRgb(r, g, b);
            }
            catch
            {
                // Fall back to default preset seed color if AccentColor has an unexpected format.
            }
        }

        return MaterialDesign3ColorGenerator.Presets[0].SeedColor;
    }

    private MaterialThemePalette BuildPalette(ThemePreferences prefs)
    {
        var seed = prefs.UseWindowsAccent
            ? ReadWindowsAccentColor()
            : ParseHexColor(prefs.SeedHex, MaterialDesign3ColorGenerator.Presets[0].SeedColor);

        return MaterialDesign3ColorGenerator.Generate(seed, prefs.IsDark);
    }

    private static void ApplyPaletteTokens(ResourceDictionary res, MaterialThemePalette p)
    {
        SetBrush(res, "M3PrimaryBrush", p.Primary);
        SetBrush(res, "M3OnPrimaryBrush", p.OnPrimary);
        SetBrush(res, "M3PrimaryContainerBrush", p.PrimaryContainer);
        SetBrush(res, "M3OnPrimaryContainerBrush", p.OnPrimaryContainer);

        SetBrush(res, "M3SecondaryBrush", p.Secondary);
        SetBrush(res, "M3OnSecondaryBrush", p.OnSecondary);
        SetBrush(res, "M3SecondaryContainerBrush", p.SecondaryContainer);
        SetBrush(res, "M3OnSecondaryContainerBrush", p.OnSecondaryContainer);

        SetBrush(res, "M3TertiaryBrush", p.Tertiary);
        SetBrush(res, "M3OnTertiaryBrush", p.OnTertiary);
        SetBrush(res, "M3TertiaryContainerBrush", p.TertiaryContainer);
        SetBrush(res, "M3OnTertiaryContainerBrush", p.OnTertiaryContainer);

        SetBrush(res, "M3SurfaceBrush", p.Surface);
        SetBrush(res, "M3SurfaceDimBrush", p.SurfaceDim);
        SetBrush(res, "M3SurfaceBrightBrush", p.SurfaceBright);
        SetBrush(res, "M3SurfaceContainerLowestBrush", p.SurfaceContainerLowest);
        SetBrush(res, "M3SurfaceContainerLowBrush", p.SurfaceContainerLow);
        SetBrush(res, "M3SurfaceContainerBrush", p.SurfaceContainer);
        SetBrush(res, "M3SurfaceContainerHighBrush", p.SurfaceContainerHigh);
        SetBrush(res, "M3SurfaceContainerHighestBrush", p.SurfaceContainerHighest);

        SetBrush(res, "M3OnSurfaceBrush", p.OnSurface);
        SetBrush(res, "M3OnSurfaceVariantBrush", p.OnSurfaceVariant);
        SetBrush(res, "M3OutlineBrush", p.Outline);
        SetBrush(res, "M3OutlineVariantBrush", p.OutlineVariant);

        SetBrush(res, "M3ErrorBrush", p.Error);
        SetBrush(res, "M3OnErrorBrush", p.OnError);
        SetBrush(res, "M3ErrorContainerBrush", p.ErrorContainer);
        SetBrush(res, "M3OnErrorContainerBrush", p.OnErrorContainer);

        SetBrush(res, "M3SuccessBrush", p.Success);
        SetBrush(res, "M3WarningBrush", p.Warning);
        SetBrush(res, "M3HoverOverlayBrush", p.HoverOverlay);
        SetBrush(res, "M3PressedOverlayBrush", p.PressedOverlay);
        SetBrush(res, "M3OnPrimaryHoverBrush", p.OnPrimaryHoverOverlay);
        SetBrush(res, "M3OnPrimaryPressedBrush", p.OnPrimaryPressedOverlay);
        SetBrush(res, "M3ModalBackdropBrush", Color.FromArgb(0x99, 0x00, 0x00, 0x00));
    }

    private static void SetBrush(ResourceDictionary res, string key, Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        res[key] = brush;
    }

    private static Color ParseHexColor(string hex, Color fallback)
    {
        try
        {
            if (ColorConverter.ConvertFromString(hex) is Color c) return c;
        }
        catch
        {
            // Use fallback
        }
        return fallback;
    }

    private ThemePreferences LoadPreferences()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath, Encoding.UTF8);
                return JsonSerializer.Deserialize<ThemePreferences>(json) ?? new ThemePreferences();
            }
        }
        catch
        {
            // Default
        }
        return new ThemePreferences();
    }

    private void SavePreferences(ThemePreferences prefs)
    {
        try
        {
            var dir = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);
            var json = JsonSerializer.Serialize(prefs, JsonDefaults.Indented);
            File.WriteAllText(_settingsPath, json, new UTF8Encoding(false));
        }
        catch
        {
            // Ignore write errors
        }
    }
}
