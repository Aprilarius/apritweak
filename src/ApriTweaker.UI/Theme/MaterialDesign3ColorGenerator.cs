using System.Windows.Media;

namespace ApriTweaker.UI.Theme;

public sealed record M3SeedPreset(string Id, string Name, Color SeedColor);

public sealed record MaterialThemePalette
{
    public required Color SeedColor { get; init; }
    public required bool IsDark { get; init; }

    public required Color Primary { get; init; }
    public required Color OnPrimary { get; init; }
    public required Color PrimaryContainer { get; init; }
    public required Color OnPrimaryContainer { get; init; }

    public required Color Secondary { get; init; }
    public required Color OnSecondary { get; init; }
    public required Color SecondaryContainer { get; init; }
    public required Color OnSecondaryContainer { get; init; }

    public required Color Tertiary { get; init; }
    public required Color OnTertiary { get; init; }
    public required Color TertiaryContainer { get; init; }
    public required Color OnTertiaryContainer { get; init; }

    public required Color Surface { get; init; }
    public required Color SurfaceDim { get; init; }
    public required Color SurfaceBright { get; init; }
    public required Color SurfaceContainerLowest { get; init; }
    public required Color SurfaceContainerLow { get; init; }
    public required Color SurfaceContainer { get; init; }
    public required Color SurfaceContainerHigh { get; init; }
    public required Color SurfaceContainerHighest { get; init; }

    public required Color OnSurface { get; init; }
    public required Color OnSurfaceVariant { get; init; }
    public required Color Outline { get; init; }
    public required Color OutlineVariant { get; init; }

    public required Color Error { get; init; }
    public required Color OnError { get; init; }
    public required Color ErrorContainer { get; init; }
    public required Color OnErrorContainer { get; init; }

    public required Color Success { get; init; }
    public required Color Warning { get; init; }
    public required Color HoverOverlay { get; init; }
    public required Color PressedOverlay { get; init; }
    public Color OnPrimaryHoverOverlay { get; init; } = Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF);
    public Color OnPrimaryPressedOverlay { get; init; } = Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF);
}

public static class MaterialDesign3ColorGenerator
{
    public static IReadOnlyList<M3SeedPreset> Presets { get; } =
    [
        new("indigo", "Electric Indigo", Color.FromRgb(0x67, 0x50, 0xA4)),
        new("teal", "Ocean Teal", Color.FromRgb(0x00, 0x89, 0x7B)),
        new("emerald", "Emerald Mint", Color.FromRgb(0x1B, 0x9E, 0x77)),
        new("coral", "Sunset Coral", Color.FromRgb(0xE0, 0x5A, 0x47)),
        new("cobalt", "Cobalt Blue", Color.FromRgb(0x2F, 0x6B, 0xFF)),
        new("amber", "Amber Gold", Color.FromRgb(0xD9, 0x77, 0x06)),
        new("crimson", "Crimson Rose", Color.FromRgb(0xC2, 0x18, 0x5B)),
        new("lavender", "Lavender Mist", Color.FromRgb(0x8E, 0x6C, 0xFF)),
        new("sage", "Forest Sage", Color.FromRgb(0x4E, 0x8D, 0x5A))
    ];

    public static MaterialThemePalette Generate(Color seed, bool isDark)
    {
        var (hue, sat, _) = RgbToHsl(seed);
        var primarySat = Math.Clamp(sat < 0.25 ? 0.55 : sat, 0.35, 0.90);
        var secondarySat = Math.Clamp(primarySat * 0.34, 0.14, 0.36);
        var tertiaryHue = (hue + 56.0) % 360.0;
        var tertiarySat = Math.Clamp(primarySat * 0.68, 0.30, 0.78);
        var neutralSat = Math.Clamp(primarySat * 0.12, 0.04, 0.10);
        var neutralVarSat = Math.Clamp(primarySat * 0.18, 0.06, 0.16);

        if (isDark)
        {
            var onSurface = Tone(hue, neutralSat, 0.91);
            return new MaterialThemePalette
            {
                SeedColor = seed,
                IsDark = true,

                Primary = Tone(hue, primarySat, 0.79),
                OnPrimary = Tone(hue, primarySat, 0.18),
                PrimaryContainer = Tone(hue, primarySat * 0.85, 0.31),
                OnPrimaryContainer = Tone(hue, primarySat, 0.92),

                Secondary = Tone(hue, secondarySat, 0.78),
                OnSecondary = Tone(hue, secondarySat, 0.18),
                SecondaryContainer = Tone(hue, secondarySat * 1.1, 0.28),
                OnSecondaryContainer = Tone(hue, secondarySat, 0.91),

                Tertiary = Tone(tertiaryHue, tertiarySat, 0.78),
                OnTertiary = Tone(tertiaryHue, tertiarySat, 0.18),
                TertiaryContainer = Tone(tertiaryHue, tertiarySat * 0.85, 0.30),
                OnTertiaryContainer = Tone(tertiaryHue, tertiarySat, 0.92),

                Surface = Tone(hue, neutralSat, 0.08),
                SurfaceDim = Tone(hue, neutralSat, 0.06),
                SurfaceBright = Tone(hue, neutralSat, 0.22),
                SurfaceContainerLowest = Tone(hue, neutralSat, 0.05),
                SurfaceContainerLow = Tone(hue, neutralSat, 0.105),
                SurfaceContainer = Tone(hue, neutralSat, 0.13),
                SurfaceContainerHigh = Tone(hue, neutralSat, 0.17),
                SurfaceContainerHighest = Tone(hue, neutralSat, 0.22),

                OnSurface = onSurface,
                OnSurfaceVariant = Tone(hue, neutralVarSat, 0.74),
                Outline = Tone(hue, neutralVarSat, 0.48),
                OutlineVariant = Tone(hue, neutralVarSat, 0.27),

                Error = Color.FromRgb(0xF2, 0xB8, 0xB5),
                OnError = Color.FromRgb(0x60, 0x14, 0x10),
                ErrorContainer = Color.FromRgb(0x8C, 0x1D, 0x18),
                OnErrorContainer = Color.FromRgb(0xF9, 0xDE, 0xDC),

                Success = Color.FromRgb(0x6D, 0xD5, 0x8C),
                Warning = Color.FromRgb(0xFF, 0xC1, 0x68),
                HoverOverlay = Color.FromArgb(0x16, onSurface.R, onSurface.G, onSurface.B),
                PressedOverlay = Color.FromArgb(0x22, onSurface.R, onSurface.G, onSurface.B),
                OnPrimaryHoverOverlay = Color.FromArgb(0x1A, 0x00, 0x00, 0x00),
                OnPrimaryPressedOverlay = Color.FromArgb(0x2C, 0x00, 0x00, 0x00)
            };
        }

        var lightOnSurface = Tone(hue, neutralSat, 0.12);
        var lightSurfaceLow = Tone(hue, neutralSat, 0.96);
        return new MaterialThemePalette
        {
            SeedColor = seed,
            IsDark = false,

            Primary = EnsureContrastOnBackground(hue, primarySat, 0.42, Colors.White, 4.5),
            OnPrimary = Colors.White,
            PrimaryContainer = Tone(hue, primarySat * 0.88, 0.89),
            OnPrimaryContainer = Tone(hue, primarySat, 0.16),

            Secondary = EnsureContrastOnBackground(hue, secondarySat, 0.42, Colors.White, 4.5),
            OnSecondary = Colors.White,
            SecondaryContainer = Tone(hue, secondarySat * 1.15, 0.88),
            OnSecondaryContainer = Tone(hue, secondarySat, 0.16),

            Tertiary = EnsureContrastOnBackground(tertiaryHue, tertiarySat, 0.42, Colors.White, 4.5),
            OnTertiary = Colors.White,
            TertiaryContainer = Tone(tertiaryHue, tertiarySat * 0.88, 0.89),
            OnTertiaryContainer = Tone(tertiaryHue, tertiarySat, 0.16),

            Surface = Tone(hue, neutralSat, 0.98),
            SurfaceDim = Tone(hue, neutralSat, 0.88),
            SurfaceBright = Tone(hue, neutralSat, 0.99),
            SurfaceContainerLowest = Colors.White,
            SurfaceContainerLow = lightSurfaceLow,
            SurfaceContainer = Tone(hue, neutralSat, 0.935),
            SurfaceContainerHigh = Tone(hue, neutralSat, 0.91),
            SurfaceContainerHighest = Tone(hue, neutralSat, 0.88),

            OnSurface = lightOnSurface,
            OnSurfaceVariant = Tone(hue, neutralVarSat, 0.34),
            Outline = Tone(hue, neutralVarSat, 0.50),
            OutlineVariant = Tone(hue, neutralVarSat, 0.78),

            Error = Color.FromRgb(0xB3, 0x26, 0x1E),
            OnError = Colors.White,
            ErrorContainer = Color.FromRgb(0xF9, 0xDE, 0xDC),
            OnErrorContainer = Color.FromRgb(0x41, 0x0E, 0x0B),

            Success = EnsureContrastColor(Color.FromRgb(0x18, 0x80, 0x38), lightSurfaceLow, 4.5),
            Warning = EnsureContrastColor(Color.FromRgb(0xB2, 0x6A, 0x00), lightSurfaceLow, 4.5),
            HoverOverlay = Color.FromArgb(0x14, lightOnSurface.R, lightOnSurface.G, lightOnSurface.B),
            PressedOverlay = Color.FromArgb(0x1E, lightOnSurface.R, lightOnSurface.G, lightOnSurface.B),
            OnPrimaryHoverOverlay = Color.FromArgb(0x1F, 0xFF, 0xFF, 0xFF),
            OnPrimaryPressedOverlay = Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)
        };
    }

    public static double GetContrastRatio(Color foreground, Color background)
    {
        var l1 = GetRelativeLuminance(foreground);
        var l2 = GetRelativeLuminance(background);
        var lighter = Math.Max(l1, l2);
        var darker = Math.Min(l1, l2);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double GetRelativeLuminance(Color c)
    {
        static double Linearize(byte channel)
        {
            var srgb = channel / 255.0;
            return srgb <= 0.03928 ? srgb / 12.92 : Math.Pow((srgb + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Linearize(c.R) + 0.7152 * Linearize(c.G) + 0.0722 * Linearize(c.B);
    }

    private static Color EnsureContrastColor(Color color, Color background, double minRatio)
    {
        if (GetContrastRatio(color, background) >= minRatio) return color;
        var (h, s, l) = RgbToHsl(color);
        return EnsureContrastOnBackground(h, s, l, background, minRatio);
    }

    private static Color EnsureContrastOnBackground(double hue, double saturation, double initialLightness, Color background, double minRatio)
    {
        var candidate = Tone(hue, saturation, initialLightness);
        if (GetContrastRatio(candidate, background) >= minRatio)
        {
            return candidate;
        }

        double low = 0.05;
        double high = initialLightness;
        var best = Tone(hue, saturation, low);
        for (var i = 0; i < 16; i++)
        {
            var mid = (low + high) / 2.0;
            var test = Tone(hue, saturation, mid);
            if (GetContrastRatio(test, background) >= minRatio)
            {
                best = test;
                low = mid;
            }
            else
            {
                high = mid;
            }
        }
        return best;
    }

    private static Color Tone(double hue, double saturation, double lightness) =>
        HslToRgb(hue, Math.Clamp(saturation, 0, 1), Math.Clamp(lightness, 0, 1));

    private static (double H, double S, double L) RgbToHsl(Color color)
    {
        var r = color.R / 255.0;
        var g = color.G / 255.0;
        var b = color.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var l = (max + min) / 2.0;

        if (Math.Abs(max - min) < 1e-6)
        {
            return (0, 0, l);
        }

        var d = max - min;
        var s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);

        double h;
        if (Math.Abs(max - r) < 1e-6)
            h = (g - b) / d + (g < b ? 6 : 0);
        else if (Math.Abs(max - g) < 1e-6)
            h = (b - r) / d + 2;
        else
            h = (r - g) / d + 4;

        return (h * 60.0, s, l);
    }

    private static Color HslToRgb(double h, double s, double l)
    {
        if (s < 1e-6)
        {
            var v = (byte)Math.Round(l * 255);
            return Color.FromRgb(v, v, v);
        }

        var q = l < 0.5 ? l * (1 + s) : l + s - l * s;
        var p = 2 * l - q;
        var hk = h / 360.0;

        var r = HueToChannel(p, q, hk + 1.0 / 3.0);
        var g = HueToChannel(p, q, hk);
        var b = HueToChannel(p, q, hk - 1.0 / 3.0);

        return Color.FromRgb(
            (byte)Math.Clamp(Math.Round(r * 255), 0, 255),
            (byte)Math.Clamp(Math.Round(g * 255), 0, 255),
            (byte)Math.Clamp(Math.Round(b * 255), 0, 255));
    }

    private static double HueToChannel(double p, double q, double t)
    {
        if (t < 0) t += 1;
        if (t > 1) t -= 1;
        if (t < 1.0 / 6.0) return p + (q - p) * 6 * t;
        if (t < 0.5) return q;
        if (t < 2.0 / 3.0) return p + (q - p) * (2.0 / 3.0 - t) * 6;
        return p;
    }
}
