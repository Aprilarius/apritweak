using ApriTweaker.Core.Models;

namespace ApriTweaker.Core.Interfaces;

public interface IWindowsThemeService
{
    Task<SecureUxThemeStatus> GetSecureUxThemeStatusAsync(CancellationToken ct = default);
    Task<(bool Success, string Message)> DownloadAndLaunchSecureUxThemeAsync(Action<string>? onProgress = null, CancellationToken ct = default);
    Task<IReadOnlyList<WindowsThemeInfo>> GetInstalledThemesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<VisualStyleOption>> GetAvailableVisualStylesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<string>> GetCursorSchemesAsync(CancellationToken ct = default);
    Task<(bool Success, string Message)> ImportThemePackageAsync(string sourcePath, CancellationToken ct = default);
    Task<(bool Success, string Message)> ApplyThemeAsync(string themeFilePath, CancellationToken ct = default);
    Task<(bool Success, string Message)> ResetToDefaultThemeAsync(bool dark = true, CancellationToken ct = default);
    Task<(bool Success, string Message)> DeleteCustomThemeAsync(WindowsThemeInfo theme, CancellationToken ct = default);
    Task<(bool Success, string Message, string? ThemePath)> BuildAndSaveCustomThemeAsync(ThemeStudioDraft draft, bool applyImmediately, CancellationToken ct = default);
    Task<(bool Success, string Message)> ExportCustomThemeZipAsync(ThemeStudioDraft draft, string outputZipPath, CancellationToken ct = default);
}
