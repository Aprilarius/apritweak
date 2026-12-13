namespace ApriTweaker.Core.Models;

public sealed record SecureUxThemeStatus(
    bool IsSupportedInEdition,
    bool IsInstalled,
    bool IsDllPresent,
    bool IsVerifierConfigured,
    string? ToolPath,
    string StatusDetailRu,
    string StatusDetailEn);

public sealed record WindowsThemeInfo(
    string Id,
    string DisplayName,
    string FilePath,
    string WallpaperPath,
    string VisualStylePath,
    bool IsCustomMsstyles,
    bool IsSystemTheme,
    bool IsDarkSystem,
    bool IsDarkApps,
    string AccentHex,
    bool IsActive)
{
    public string ModeBadge => IsDarkSystem && IsDarkApps
        ? "Dark"
        : !IsDarkSystem && !IsDarkApps
            ? "Light"
            : "Hybrid";

    public bool HasWallpaper => !string.IsNullOrWhiteSpace(WallpaperPath);
}

public sealed record VisualStyleOption(
    string Name,
    string FilePath,
    bool IsBuiltIn);

public sealed record ThemeStudioDraft(
    string Name,
    string Author,
    string BaseVisualStylePath,
    bool IsDarkSystem,
    bool IsDarkApps,
    string AccentHex,
    bool AccentOnTitlebar,
    bool EnableTransparency,
    string WallpaperPath,
    string WallpaperStyle,
    string CursorScheme,
    string SoundScheme);
