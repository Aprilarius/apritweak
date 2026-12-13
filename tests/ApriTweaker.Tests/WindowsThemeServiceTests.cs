using System.IO;
using System.IO.Compression;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;
using Xunit;

namespace ApriTweaker.Tests;

public sealed class WindowsThemeServiceTests
{
    private sealed class StubRegistry : IRegistryAccessor
    {
        public RegistryReadResult ReadValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) =>
            new(false, null, null);
        public void WriteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName, RegistryDataType dataType, object value) { }
        public void DeleteValue(RegistryHiveKind hive, RegistryBitness view, string subKey, string valueName) { }
    }

    [Fact]
    public void GenerateAndParseThemeFile_RoundTripsAllKeyFields()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"apri-theme-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var draft = new ThemeStudioDraft(
                Name: "Neon Midnight",
                Author: "Bahadur",
                BaseVisualStylePath: @"C:\Windows\Resources\Themes\Custom\Midnight.msstyles",
                IsDarkSystem: true,
                IsDarkApps: false,
                AccentHex: "#1E88E5",
                AccentOnTitlebar: true,
                EnableTransparency: true,
                WallpaperPath: string.Empty,
                WallpaperStyle: "Fit",
                CursorScheme: "Windows Default",
                SoundScheme: "None");

            var ini = WindowsThemeService.GenerateThemeFileContent(draft);
            var themeFile = Path.Combine(tempDir, "NeonMidnight.theme");
            File.WriteAllText(themeFile, ini);

            var parsed = WindowsThemeService.ParseThemeFile(themeFile);
            Assert.NotNull(parsed);
            Assert.Equal("Neon Midnight", parsed!.DisplayName);
            Assert.True(parsed.IsDarkSystem);
            Assert.False(parsed.IsDarkApps);
            Assert.Equal("Hybrid", parsed.ModeBadge);
            Assert.Equal("#1E88E5", parsed.AccentHex);
            Assert.True(parsed.IsCustomMsstyles);
            Assert.False(parsed.IsSystemTheme);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    [Fact]
    public void ExtractZipSafely_BlocksZipSlipTraversal()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"apri-zipslip-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var zipPath = Path.Combine(tempDir, "evil.zip");
        var extractDir = Path.Combine(tempDir, "out");
        Directory.CreateDirectory(extractDir);
        try
        {
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("../../evil.txt");
                using var w = new StreamWriter(entry.Open());
                w.Write("pwned");
            }

            Assert.Throws<InvalidDataException>(() => WindowsThemeService.ExtractZipSafely(zipPath, extractDir));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    [Fact]
    public async Task DeleteCustomThemeAsync_ProtectsBuiltInSystemThemes()
    {
        using var svc = new WindowsThemeService(new StubRegistry());
        var sysTheme = new WindowsThemeInfo(
            Id: @"C:\Windows\Resources\Themes\aero.theme",
            DisplayName: "Windows",
            FilePath: @"C:\Windows\Resources\Themes\aero.theme",
            WallpaperPath: string.Empty,
            VisualStylePath: @"C:\Windows\Resources\Themes\Aero\Aero.msstyles",
            IsCustomMsstyles: false,
            IsSystemTheme: true,
            IsDarkSystem: false,
            IsDarkApps: false,
            AccentHex: "#0078D7",
            IsActive: false);

        var (ok, _) = await svc.DeleteCustomThemeAsync(sysTheme);
        Assert.False(ok);
        Assert.True(WindowsThemeService.IsProtectedSystemThemeFile(@"C:\Windows\Resources\Themes\dark.theme"));
        Assert.False(WindowsThemeService.IsProtectedSystemThemeFile(@"C:\Users\Test\MyCustom.theme"));
    }

    [Fact]
    public async Task SecureUxTheme_RespectsStoreBuildFlag()
    {
        using var svc = new WindowsThemeService(new StubRegistry());
        var status = await svc.GetSecureUxThemeStatusAsync();
        Assert.Equal(!AppBuildInfo.IsStoreBuild, status.IsSupportedInEdition);

        if (AppBuildInfo.IsStoreBuild)
        {
            var (ok, _) = await svc.DownloadAndLaunchSecureUxThemeAsync();
            Assert.False(ok);
        }
    }

    [Fact]
    public void SanitizeFileName_BlocksReservedDeviceNamesAndEmpty()
    {
        Assert.Equal("ApriCustomTheme", WindowsThemeService.SanitizeFileName("CON"));
        Assert.Equal("ApriCustomTheme", WindowsThemeService.SanitizeFileName("nul"));
        Assert.Equal("ApriCustomTheme", WindowsThemeService.SanitizeFileName("   ...   "));
        Assert.Equal("My_Theme", WindowsThemeService.SanitizeFileName("My:Theme"));
    }
}
