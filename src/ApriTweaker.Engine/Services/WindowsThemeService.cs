using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;
using Microsoft.Win32;

namespace ApriTweaker.Engine.Services;

/// <summary>
/// Manages Windows .theme / .msstyles libraries, SecureUxTheme patch status & launcher (Standalone only),
/// safe .zip/.theme import with Zip-Slip protection, and custom .theme generation/export.
/// </summary>
public sealed class WindowsThemeService : IWindowsThemeService, IDisposable
{
    private const string SecureUxLatestApi = "https://api.github.com/repos/namazso/SecureUxTheme/releases/latest";
    private const string IfeoWinlogonSubKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\winlogon.exe";
    private const string PersonalizeSubKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string DwmSubKey = @"Software\Microsoft\Windows\DWM";
    private const string HighContrastThemesSubKey = @"Software\Microsoft\Windows\CurrentVersion\Themes";
    private const string CursorSchemesSubKey = @"Control Panel\Cursors\Schemes";

    private static readonly HashSet<string> ProtectedSystemThemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "aero.theme",
        "dark.theme",
        "themeA.theme",
        "themeB.theme",
        "themeC.theme",
        "themeD.theme",
        "spotlight.theme",
        "flowers.theme",
        "capturedMotion.theme",
        "sunrise.theme",
        "glow.theme"
    };

    private readonly IRegistryAccessor _registry;
    private readonly HttpClient _http;
    private readonly bool _ownsHttp;
    private bool _disposed;

    public WindowsThemeService(IRegistryAccessor registry, HttpMessageHandler? httpHandler = null)
    {
        _registry = registry;
        if (httpHandler is null)
        {
            _http = new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(5) }, disposeHandler: true);
            _ownsHttp = true;
        }
        else
        {
            _http = new HttpClient(httpHandler, disposeHandler: false);
            _ownsHttp = false;
        }
        _http.Timeout = TimeSpan.FromSeconds(45);
        _http.DefaultRequestHeaders.UserAgent.Clear();
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ApriTweaker", "6.0.0"));
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
    }

    public static string GetSystemThemesDir()
    {
        var winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        return Path.Combine(string.IsNullOrWhiteSpace(winDir) ? @"C:\Windows" : winDir, "Resources", "Themes");
    }

    public static string GetUserThemesDir()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(local, "Microsoft", "Windows", "Themes");
    }

    public static string GetSecureUxToolPath() =>
        Path.Combine(AppDataPaths.GetRootDirectory(), "Tools", "SecureUxTheme", "SecureUxTheme_x64.msi");

    public Task<SecureUxThemeStatus> GetSecureUxThemeStatusAsync(CancellationToken ct = default)
    {
        if (AppBuildInfo.IsStoreBuild)
        {
            return Task.FromResult(new SecureUxThemeStatus(
                IsSupportedInEdition: false,
                IsInstalled: false,
                IsDllPresent: false,
                IsVerifierConfigured: false,
                ToolPath: null,
                StatusDetailRu: "Патчер SecureUxTheme отключён в Microsoft Store Edition. Доступны стандартные темы и Theme Studio.",
                StatusDetailEn: "SecureUxTheme patcher is disabled in Microsoft Store Edition. Standard themes and Theme Studio remain available."));
        }

        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            var sys32 = Environment.GetFolderPath(Environment.SpecialFolder.System);
            var dllPath = Path.Combine(sys32, "SecureUxTheme.dll");
            var isDllPresent = File.Exists(dllPath);

            var isVerifierConfigured = false;
            try
            {
                using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = hklm.OpenSubKey(IfeoWinlogonSubKey, writable: false);
                var verifier = key?.GetValue("VerifierDlls")?.ToString() ?? string.Empty;
                isVerifierConfigured = verifier.Contains("SecureUxTheme", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                // Ignore restricted IFEO read
            }

            var toolPath = GetSecureUxToolPath();
            var existingTool = File.Exists(toolPath) ? toolPath : null;
            var installed = isDllPresent && isVerifierConfigured;

            string detailRu, detailEn;
            if (installed)
            {
                detailRu = "SecureUxTheme установлен и активен — можно устанавливать любые сторонние темы (.msstyles).";
                detailEn = "SecureUxTheme is installed and active — third-party custom visual styles (.msstyles) are unlocked.";
            }
            else if (isDllPresent || isVerifierConfigured)
            {
                detailRu = "SecureUxTheme установлен частично (требуется перезагрузка или повторный запуск ThemeTool).";
                detailEn = "SecureUxTheme is partially configured (reboot or re-run ThemeTool to finalize).";
            }
            else
            {
                detailRu = "SecureUxTheme не установлен. Нажмите кнопку ниже, чтобы скачать официальный ThemeTool и пропатчить систему без изменения системных файлов.";
                detailEn = "SecureUxTheme is not installed. Click below to download the official ThemeTool and patch safely without modifying system DLLs on disk.";
            }

            return new SecureUxThemeStatus(true, installed, isDllPresent, isVerifierConfigured, existingTool, detailRu, detailEn);
        }, ct);
    }

    public async Task<(bool Success, string Message)> DownloadAndLaunchSecureUxThemeAsync(Action<string>? onProgress = null, CancellationToken ct = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (AppBuildInfo.IsStoreBuild)
            return (false, "SecureUxTheme отключён в Microsoft Store Edition.");

        var toolDir = Path.Combine(AppDataPaths.GetRootDirectory(), "Tools", "SecureUxTheme");
        Directory.CreateDirectory(toolDir);

        try
        {
            var archSuffix = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture switch
            {
                System.Runtime.InteropServices.Architecture.Arm64 => "ARM64",
                System.Runtime.InteropServices.Architecture.X86 => "x86",
                _ => "x64"
            };
            var preferredMsi = $"SecureUxTheme_{archSuffix}.msi";
            var cachedMsi = Path.Combine(toolDir, preferredMsi);
            var launchPath = File.Exists(cachedMsi) ? cachedMsi : null;

            if (launchPath is null)
            {
                onProgress?.Invoke("Запрос последнего релиза namazso/SecureUxTheme на GitHub...");
                using var resp = await _http.GetAsync(SecureUxLatestApi, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                resp.EnsureSuccessStatusCode();
                await using var stream = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct).ConfigureAwait(false);

                string? downloadUrl = null;
                string? assetFileName = null;
                if (doc.RootElement.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var name = asset.TryGetProperty("name", out var n) ? n.GetString() ?? string.Empty : string.Empty;
                        var url = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
                        if (!IsAllowedSecureUxUrl(url)) continue;

                        if (name.Equals(preferredMsi, StringComparison.OrdinalIgnoreCase))
                        {
                            downloadUrl = url;
                            assetFileName = name;
                            break;
                        }
                        if (downloadUrl is null && (name.Equals("ThemeTool.exe", StringComparison.OrdinalIgnoreCase)
                            || (name.Contains(archSuffix, StringComparison.OrdinalIgnoreCase) && name.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))))
                        {
                            downloadUrl = url;
                            assetFileName = name;
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(downloadUrl) || string.IsNullOrWhiteSpace(assetFileName))
                {
                    return (false, $"Не удалось найти установщик {preferredMsi} в последнем релизе SecureUxTheme.");
                }

                launchPath = Path.Combine(toolDir, assetFileName);
                onProgress?.Invoke($"Скачивание официального {assetFileName}...");
                using var dlResp = await _http.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                dlResp.EnsureSuccessStatusCode();
                var bytes = await dlResp.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
                await File.WriteAllBytesAsync(launchPath, bytes, ct).ConfigureAwait(false);
            }

            onProgress?.Invoke($"Запуск установщика {Path.GetFileName(launchPath)}...");
            if (launchPath.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
            {
                using var _ = Process.Start(new ProcessStartInfo("msiexec.exe", $"/i \"{launchPath}\"")
                {
                    UseShellExecute = true
                });
            }
            else
            {
                using var _ = Process.Start(new ProcessStartInfo(launchPath)
                {
                    UseShellExecute = true,
                    Verb = "runas"
                });
            }

            return (true, $"Запущен официальный установщик {Path.GetFileName(launchPath)}. Завершите установку (или удаление) и перезагрузите ПК.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (false, $"Ошибка SecureUxTheme: {ex.Message}");
        }
    }

    public Task<IReadOnlyList<WindowsThemeInfo>> GetInstalledThemesAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<WindowsThemeInfo>>(() =>
        {
            var activeThemePath = ReadCurrentThemePath();
            var results = new List<WindowsThemeInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var dirs = new[] { GetSystemThemesDir(), GetUserThemesDir() };
            foreach (var dir in dirs)
            {
                ct.ThrowIfCancellationRequested();
                if (!Directory.Exists(dir)) continue;

                IEnumerable<string> files;
                try
                {
                    files = Directory.EnumerateFiles(dir, "*.theme", SearchOption.TopDirectoryOnly);
                }
                catch
                {
                    continue;
                }

                foreach (var file in files)
                {
                    ct.ThrowIfCancellationRequested();
                    if (!seen.Add(file)) continue;
                    var info = ParseThemeFile(file, activeThemePath);
                    if (info is not null) results.Add(info);
                }
            }

            return results
                .OrderByDescending(t => t.IsActive)
                .ThenBy(t => t.IsSystemTheme)
                .ThenBy(t => t.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }, ct);
    }

    public Task<IReadOnlyList<VisualStyleOption>> GetAvailableVisualStylesAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<VisualStyleOption>>(() =>
        {
            var list = new List<VisualStyleOption>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var sysThemes = GetSystemThemesDir();

            var aeroPath = Path.Combine(sysThemes, "Aero", "Aero.msstyles");
            if (File.Exists(aeroPath))
            {
                seen.Add(aeroPath);
                list.Add(new VisualStyleOption("Windows Aero (Standard)", aeroPath, true));
            }

            foreach (var dir in new[] { sysThemes, GetUserThemesDir() })
            {
                ct.ThrowIfCancellationRequested();
                if (!Directory.Exists(dir)) continue;
                try
                {
                    foreach (var ms in Directory.EnumerateFiles(dir, "*.msstyles", SearchOption.AllDirectories))
                    {
                        ct.ThrowIfCancellationRequested();
                        if (!seen.Add(ms)) continue;
                        var name = Path.GetFileNameWithoutExtension(ms);
                        var isBuiltIn = ms.EndsWith(@"\Aero\Aero.msstyles", StringComparison.OrdinalIgnoreCase)
                                        || ms.EndsWith(@"\Aero\aerolite.msstyles", StringComparison.OrdinalIgnoreCase);
                        list.Add(new VisualStyleOption(name, ms, isBuiltIn));
                    }
                }
                catch
                {
                    // Skip unreadable folders
                }
            }

            if (list.Count == 0)
            {
                list.Add(new VisualStyleOption("Windows Aero (Standard)", @"%ResourceDir%\Themes\Aero\Aero.msstyles", true));
            }

            return list;
        }, ct);
    }

    public Task<IReadOnlyList<string>> GetCursorSchemesAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<string>>(() =>
        {
            var schemes = new List<string> { "Windows Default" };
            try
            {
                using var hkcu = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64);
                using var key = hkcu.OpenSubKey(CursorSchemesSubKey, writable: false);
                if (key is not null)
                {
                    foreach (var name in key.GetValueNames().OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
                    {
                        if (!string.IsNullOrWhiteSpace(name) && !schemes.Contains(name, StringComparer.OrdinalIgnoreCase))
                            schemes.Add(name);
                    }
                }
            }
            catch
            {
                // Ignore
            }
            return schemes;
        }, ct);
    }

    public Task<(bool Success, string Message)> ImportThemePackageAsync(string sourcePath, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
                return (false, "Выбранный файл темы не найден.");

            var ext = Path.GetExtension(sourcePath);
            var targetDir = Directory.Exists(GetSystemThemesDir()) ? GetSystemThemesDir() : GetUserThemesDir();

            try
            {
                if (ext.Equals(".theme", StringComparison.OrdinalIgnoreCase))
                {
                    var dest = Path.Combine(targetDir, Path.GetFileName(sourcePath));
                    try
                    {
                        File.Copy(sourcePath, dest, overwrite: true);
                    }
                    catch (UnauthorizedAccessException)
                    {
                        Directory.CreateDirectory(GetUserThemesDir());
                        dest = Path.Combine(GetUserThemesDir(), Path.GetFileName(sourcePath));
                        File.Copy(sourcePath, dest, overwrite: true);
                    }
                    return (true, $"Тема «{Path.GetFileNameWithoutExtension(dest)}» импортирована.");
                }

                if (ext.Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    var tempExtract = Path.Combine(Path.GetTempPath(), $"apri-theme-{Guid.NewGuid():N}");
                    Directory.CreateDirectory(tempExtract);
                    try
                    {
                        ExtractZipSafely(sourcePath, tempExtract, ct);

                        var themeFiles = Directory.GetFiles(tempExtract, "*.theme", SearchOption.AllDirectories);
                        if (themeFiles.Length == 0)
                            return (false, "В архиве не найдено ни одного файла .theme.");

                        var importedCount = 0;
                        foreach (var tf in themeFiles)
                        {
                            ct.ThrowIfCancellationRequested();
                            var sourceFolder = Path.GetDirectoryName(tf)!;
                            try
                            {
                                CopyThemeDirectoryContents(sourceFolder, targetDir, ct);
                            }
                            catch (UnauthorizedAccessException)
                            {
                                var userDir = GetUserThemesDir();
                                Directory.CreateDirectory(userDir);
                                CopyThemeDirectoryContents(sourceFolder, userDir, ct);
                            }
                            importedCount++;
                        }

                        return (true, $"Импортировано тем из архива: {importedCount}.");
                    }
                    finally
                    {
                        try { if (Directory.Exists(tempExtract)) Directory.Delete(tempExtract, recursive: true); } catch { }
                    }
                }

                return (false, "Поддерживаются только файлы .theme и архивы .zip.");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка импорта темы: {ex.Message}");
            }
        }, ct);
    }

    public async Task<(bool Success, string Message)> ApplyThemeAsync(string themeFilePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(themeFilePath) || !File.Exists(themeFilePath))
            return (false, "Файл темы не найден.");

        try
        {
            using var proc = Process.Start(new ProcessStartInfo(themeFilePath)
            {
                UseShellExecute = true
            });

            // Wait briefly for Windows to apply the .theme, then close auto-opened Settings window if desired
            await Task.Delay(1200, ct).ConfigureAwait(false);
            return (true, $"Тема «{Path.GetFileNameWithoutExtension(themeFilePath)}» применена.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (false, $"Не удалось применить тему: {ex.Message}");
        }
    }

    public Task<(bool Success, string Message)> ResetToDefaultThemeAsync(bool dark = true, CancellationToken ct = default)
    {
        var sysDir = GetSystemThemesDir();
        var candidate = Path.Combine(sysDir, dark ? "dark.theme" : "aero.theme");
        if (!File.Exists(candidate))
            candidate = Path.Combine(sysDir, "aero.theme");
        return ApplyThemeAsync(candidate, ct);
    }

    public Task<(bool Success, string Message)> DeleteCustomThemeAsync(WindowsThemeInfo theme, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();
            if (theme.IsSystemTheme || IsProtectedSystemThemeFile(theme.FilePath))
                return (false, "Системную тему Windows удалять нельзя.");

            if (!File.Exists(theme.FilePath))
                return (false, "Файл темы уже отсутствует.");

            try
            {
                File.Delete(theme.FilePath);
                return (true, $"Пользовательская тема «{theme.DisplayName}» удалена.");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка удаления: {ex.Message}");
            }
        }, ct);
    }

    public async Task<(bool Success, string Message, string? ThemePath)> BuildAndSaveCustomThemeAsync(
        ThemeStudioDraft draft,
        bool applyImmediately,
        CancellationToken ct = default)
    {
        try
        {
            var safeName = SanitizeFileName(string.IsNullOrWhiteSpace(draft.Name) ? "ApriCustomTheme" : draft.Name.Trim());
            var userThemesDir = GetUserThemesDir();
            Directory.CreateDirectory(userThemesDir);

            var resolvedWallpaper = draft.WallpaperPath?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(resolvedWallpaper) && File.Exists(resolvedWallpaper))
            {
                var assetsDir = Path.Combine(userThemesDir, safeName + "_Assets");
                Directory.CreateDirectory(assetsDir);
                var copiedWall = Path.Combine(assetsDir, Path.GetFileName(resolvedWallpaper));
                File.Copy(resolvedWallpaper, copiedWall, overwrite: true);
                resolvedWallpaper = copiedWall;
            }

            var finalDraft = draft with { WallpaperPath = resolvedWallpaper };
            var content = GenerateThemeFileContent(finalDraft);
            var themePath = Path.Combine(userThemesDir, safeName + ".theme");
            await File.WriteAllTextAsync(themePath, content, new UTF8Encoding(false), ct).ConfigureAwait(false);

            if (applyImmediately)
            {
                var (ok, msg) = await ApplyThemeAsync(themePath, ct).ConfigureAwait(false);
                if (ok)
                {
                    ApplyPersonalizationOverrides(finalDraft);
                }
                return (ok, ok ? $"Тема «{draft.Name}» создана и применена." : msg, themePath);
            }

            return (true, $"Тема «{draft.Name}» сохранена: {Path.GetFileName(themePath)}", themePath);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (false, $"Ошибка создания темы: {ex.Message}", null);
        }
    }

    public async Task<(bool Success, string Message)> ExportCustomThemeZipAsync(
        ThemeStudioDraft draft,
        string outputZipPath,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(outputZipPath))
            return (false, "Не указан путь сохранения архива.");

        var tempDir = Path.Combine(Path.GetTempPath(), $"apri-export-theme-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            var safeName = SanitizeFileName(string.IsNullOrWhiteSpace(draft.Name) ? "ApriCustomTheme" : draft.Name.Trim());
            var portableWallpaper = string.Empty;
            if (!string.IsNullOrWhiteSpace(draft.WallpaperPath) && File.Exists(draft.WallpaperPath))
            {
                var wallName = Path.GetFileName(draft.WallpaperPath);
                File.Copy(draft.WallpaperPath, Path.Combine(tempDir, wallName), overwrite: true);
                portableWallpaper = wallName;
            }

            var content = GenerateThemeFileContent(draft with { WallpaperPath = portableWallpaper });
            await File.WriteAllTextAsync(Path.Combine(tempDir, safeName + ".theme"), content, new UTF8Encoding(false), ct).ConfigureAwait(false);

            if (File.Exists(outputZipPath)) File.Delete(outputZipPath);
            ZipFile.CreateFromDirectory(tempDir, outputZipPath, CompressionLevel.Optimal, includeBaseDirectory: false);
            return (true, $"Пакет темы экспортирован: {Path.GetFileName(outputZipPath)}");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (false, $"Ошибка экспорта архива: {ex.Message}");
        }
        finally
        {
            try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    public static WindowsThemeInfo? ParseThemeFile(string filePath, string? activeThemePath = null)
    {
        try
        {
            var lines = File.ReadAllLines(filePath);
            var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            string currentSection = string.Empty;

            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith(';')) continue;
                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    currentSection = line[1..^1].Trim();
                    if (!sections.ContainsKey(currentSection))
                        sections[currentSection] = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    continue;
                }

                var eq = line.IndexOf('=');
                if (eq > 0 && sections.TryGetValue(currentSection, out var dict))
                {
                    var key = line[..eq].Trim();
                    var val = line[(eq + 1)..].Trim();
                    dict[key] = val;
                }
            }

            string GetVal(string section, string key) =>
                sections.TryGetValue(section, out var d) && d.TryGetValue(key, out var v) ? v : string.Empty;

            var rawName = GetVal("Theme", "DisplayName");
            var displayName = string.IsNullOrWhiteSpace(rawName) || rawName.StartsWith('@')
                ? Path.GetFileNameWithoutExtension(filePath)
                : rawName;

            var wallpaper = ExpandThemePath(GetVal(@"Control Panel\Desktop", "Wallpaper"), Path.GetDirectoryName(filePath));
            var vsPath = ExpandThemePath(GetVal("VisualStyles", "Path"), Path.GetDirectoryName(filePath));
            var sysMode = GetVal("VisualStyles", "SystemMode");
            var appMode = GetVal("VisualStyles", "AppMode");
            var isDarkSystem = sysMode.Equals("Dark", StringComparison.OrdinalIgnoreCase);
            var isDarkApps = appMode.Equals("Dark", StringComparison.OrdinalIgnoreCase);

            var colorHex = ParseThemeColorHex(GetVal("VisualStyles", "ColorizationColor"));
            var isCustomMsstyles = !string.IsNullOrWhiteSpace(vsPath)
                                   && !vsPath.EndsWith("Aero.msstyles", StringComparison.OrdinalIgnoreCase)
                                   && !vsPath.EndsWith("aerolite.msstyles", StringComparison.OrdinalIgnoreCase);

            var isSystem = IsProtectedSystemThemeFile(filePath);
            var isActive = !string.IsNullOrWhiteSpace(activeThemePath)
                           && string.Equals(Path.GetFullPath(filePath), Path.GetFullPath(activeThemePath), StringComparison.OrdinalIgnoreCase);

            return new WindowsThemeInfo(
                Id: filePath,
                DisplayName: displayName,
                FilePath: filePath,
                WallpaperPath: File.Exists(wallpaper) ? wallpaper : string.Empty,
                VisualStylePath: vsPath,
                IsCustomMsstyles: isCustomMsstyles,
                IsSystemTheme: isSystem,
                IsDarkSystem: isDarkSystem,
                IsDarkApps: isDarkApps,
                AccentHex: colorHex,
                IsActive: isActive);
        }
        catch
        {
            return null;
        }
    }

    public static string GenerateThemeFileContent(ThemeStudioDraft draft)
    {
        var sb = new StringBuilder();
        var displayName = string.IsNullOrWhiteSpace(draft.Name) ? "ApriTweaker Custom Theme" : draft.Name.Trim();
        var author = string.IsNullOrWhiteSpace(draft.Author) ? "ApriTweaker Studio" : draft.Author.Trim();
        var vsPath = string.IsNullOrWhiteSpace(draft.BaseVisualStylePath)
            ? @"%ResourceDir%\Themes\Aero\Aero.msstyles"
            : draft.BaseVisualStylePath.Trim();

        var (wpStyle, tileWp) = (draft.WallpaperStyle ?? "Fill").ToUpperInvariant() switch
        {
            "FIT" => ("6", "0"),
            "STRETCH" => ("2", "0"),
            "TILE" => ("0", "1"),
            "CENTER" => ("0", "0"),
            _ => ("10", "0") // Fill
        };

        var argb = ToWindowsArgb(draft.AccentHex);

        sb.AppendLine("; Created with ApriTweaker Theme Studio");
        sb.AppendLine(CultureInfo.InvariantCulture, $"; Author: {author}");
        sb.AppendLine();
        sb.AppendLine("[Theme]");
        sb.AppendLine(CultureInfo.InvariantCulture, $"DisplayName={displayName}");
        sb.AppendLine();
        sb.AppendLine(@"[Control Panel\Desktop]");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Wallpaper={draft.WallpaperPath ?? string.Empty}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"TileWallpaper={tileWp}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"WallpaperStyle={wpStyle}");
        sb.AppendLine();
        sb.AppendLine("[VisualStyles]");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Path={vsPath}");
        sb.AppendLine("ColorStyle=NormalColor");
        sb.AppendLine("Size=NormalSize");
        sb.AppendLine("AutoColorization=0");
        sb.AppendLine(CultureInfo.InvariantCulture, $"ColorizationColor={argb}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"SystemMode={(draft.IsDarkSystem ? "Dark" : "Light")}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"AppMode={(draft.IsDarkApps ? "Dark" : "Light")}");
        sb.AppendLine();
        sb.AppendLine("[Sounds]");
        sb.AppendLine(CultureInfo.InvariantCulture, $"SchemeName={(string.Equals(draft.SoundScheme, "None", StringComparison.OrdinalIgnoreCase) ? ".None" : ".Default")}");
        sb.AppendLine();
        sb.AppendLine("[MasterThemeSelector]");
        sb.AppendLine("MTSM=RJSPBS");
        return sb.ToString();
    }

    private const int MaxZipEntries = 2000;
    private const long MaxZipTotalBytes = 250L * 1024 * 1024; // 250 MB zip-bomb guard

    public static void ExtractZipSafely(string zipPath, string destinationDir, CancellationToken ct = default)
    {
        var fullDestRoot = Path.GetFullPath(destinationDir);
        if (!fullDestRoot.EndsWith(Path.DirectorySeparatorChar))
            fullDestRoot += Path.DirectorySeparatorChar;

        using var archive = ZipFile.OpenRead(zipPath);
        if (archive.Entries.Count > MaxZipEntries)
            throw new InvalidDataException($"Archive exceeds maximum allowed entry count ({MaxZipEntries}).");

        long totalExtracted = 0;
        var buffer = new byte[81920];
        foreach (var entry in archive.Entries)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(entry.Name)) continue; // Directory entry

            var combined = Path.GetFullPath(Path.Combine(destinationDir, entry.FullName));
            if (!combined.StartsWith(fullDestRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Blocked unsafe zip entry path: {entry.FullName}");
            }

            var parent = Path.GetDirectoryName(combined);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);

            using var src = entry.Open();
            using var dst = File.Create(combined);
            int read;
            while ((read = src.Read(buffer, 0, buffer.Length)) > 0)
            {
                ct.ThrowIfCancellationRequested();
                totalExtracted += read;
                if (totalExtracted > MaxZipTotalBytes)
                    throw new InvalidDataException($"Archive exceeds maximum allowed uncompressed size ({MaxZipTotalBytes / (1024 * 1024)} MB).");
                dst.Write(buffer, 0, read);
            }
        }
    }

    public static bool IsProtectedSystemThemeFile(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return false;
        var fileName = Path.GetFileName(filePath);
        return ProtectedSystemThemes.Contains(fileName);
    }

    private void ApplyPersonalizationOverrides(ThemeStudioDraft draft)
    {
        try
        {
            _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, PersonalizeSubKey, "SystemUsesLightTheme", RegistryDataType.DWord, draft.IsDarkSystem ? 0 : 1);
            _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, PersonalizeSubKey, "AppsUseLightTheme", RegistryDataType.DWord, draft.IsDarkApps ? 0 : 1);
            _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, PersonalizeSubKey, "EnableTransparency", RegistryDataType.DWord, draft.EnableTransparency ? 1 : 0);
            _registry.WriteValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, DwmSubKey, "ColorPrevalence", RegistryDataType.DWord, draft.AccentOnTitlebar ? 1 : 0);
        }
        catch
        {
            // Non-critical personalization write
        }
    }

    private static void CopyThemeDirectoryContents(string sourceDir, string destDir, CancellationToken ct)
    {
        Directory.CreateDirectory(destDir);
        foreach (var file in Directory.EnumerateFiles(sourceDir, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            var rel = Path.GetRelativePath(sourceDir, file);
            var target = Path.Combine(destDir, rel);
            var parent = Path.GetDirectoryName(target);
            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
            File.Copy(file, target, overwrite: true);
        }
    }

    private string? ReadCurrentThemePath()
    {
        try
        {
            var res = _registry.ReadValue(RegistryHiveKind.CurrentUser, RegistryBitness.Registry64, HighContrastThemesSubKey, "CurrentTheme");
            return res.Exists ? res.Value?.ToString() : null;
        }
        catch
        {
            return null;
        }
    }

    private static string ExpandThemePath(string raw, string? baseDir)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var expanded = raw
            .Replace("%ResourceDir%", Path.Combine(winDir, "Resources"), StringComparison.OrdinalIgnoreCase)
            .Replace("%SystemRoot%", winDir, StringComparison.OrdinalIgnoreCase);
        expanded = Environment.ExpandEnvironmentVariables(expanded);
        if (!Path.IsPathRooted(expanded) && !string.IsNullOrWhiteSpace(baseDir))
        {
            expanded = Path.Combine(baseDir, expanded);
        }
        return expanded;
    }

    private static string ParseThemeColorHex(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "#6750A4";
        var cleaned = raw.Trim();
        if (cleaned.StartsWith("0X", StringComparison.OrdinalIgnoreCase))
            cleaned = cleaned[2..];
        if (cleaned.Length == 8)
            return "#" + cleaned[2..].ToUpperInvariant();
        if (cleaned.Length == 6)
            return "#" + cleaned.ToUpperInvariant();
        return "#6750A4";
    }

    private static string ToWindowsArgb(string? hex)
    {
        var clean = (hex ?? "#6750A4").Trim().TrimStart('#');
        if (clean.Length != 6 || !int.TryParse(clean, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _))
            clean = "6750A4";
        return "0XC4" + clean.ToUpperInvariant();
    }

    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(name.Length);
        foreach (var ch in name)
        {
            sb.Append(invalid.Contains(ch) ? '_' : ch);
        }
        var cleaned = sb.ToString().Trim().Trim('.');
        if (string.IsNullOrWhiteSpace(cleaned) || ReservedDeviceNames.Contains(cleaned))
        {
            return "ApriCustomTheme";
        }
        return cleaned;
    }

    private static bool IsAllowedSecureUxUrl(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == Uri.UriSchemeHttps
        && (uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("objects.githubusercontent.com", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("release-assets.githubusercontent.com", StringComparison.OrdinalIgnoreCase));

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_ownsHttp) _http.Dispose();
    }
}
