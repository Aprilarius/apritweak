using ApriTweaker.Core.Models;

namespace ApriTweaker.Engine.Services;

public sealed class SystemCleanerService
{
    private sealed record CleanerSpec(string Id, string Title, string Description, string Path, string SearchPattern = "*");

    private static IReadOnlyList<CleanerSpec> GetSpecs()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

        return
        [
            new("user-temp", "Временные файлы пользователя (%TEMP%)", "Остаточные файлы установщиков, распаковки и приложений.", Path.GetTempPath()),
            new("win-temp", "Системные временные файлы (Windows\\Temp)", "Служебные временные файлы служб и обновлений.", Path.Combine(winDir, "Temp")),
            new("thumb-cache", "Кэш миниатюр и иконок Проводника", "Файлы thumbcache_*.db и iconcache_*.db (пересоздадутся автоматически).", Path.Combine(localAppData, "Microsoft", "Windows", "Explorer"), "*cache_*.db"),
            new("dx-shader", "Кэш шейдеров DirectX (D3DSCache)", "Устаревшие скомпилированные шейдеры игр.", Path.Combine(localAppData, "D3DSCache")),
            new("nvidia-dxcache", "Кэш шейдеров NVIDIA (DXCache / GLCache)", "Шейдерный кэш видеодрайвера NVIDIA (безопасно пересобирается при запуске игр).", Path.Combine(localAppData, "NVIDIA", "DXCache")),
            new("nvidia-glcache", "OpenGL/Vulkan кэш NVIDIA (GLCache)", "Локальный кэш скомпилированных OpenGL/Vulkan программ NVIDIA.", Path.Combine(localAppData, "NVIDIA", "GLCache")),
            new("amd-dxcache", "Кэш шейдеров AMD (DxCache)", "Шейдерный кэш видеодрайвера AMD Radeon.", Path.Combine(localAppData, "AMD", "DxCache")),
            new("intel-shadercache", "Кэш шейдеров Intel (ShaderCache)", "Шейдерный кэш интегрированной и дискретной графики Intel.", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "AppData", "LocalLow", "Intel", "ShaderCache")),
            new("crash-dumps", "Локальные дампы сбоев приложений (CrashDumps)", "Крупные .dmp-файлы упавших программ в LocalAppData\\CrashDumps.", Path.Combine(localAppData, "CrashDumps")),
            new("wu-download", "Кэш загрузок Windows Update", "Уже установленные пакеты в SoftwareDistribution\\Download.", Path.Combine(winDir, "SoftwareDistribution", "Download")),
            new("wer-reports", "Отчёты о сбоях Windows (WER)", "Архивы дампов и отчётов об ошибках.", Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportArchive"))
        ];
    }

    public Task<IReadOnlyList<CleanupTargetInfo>> ScanAsync(CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<CleanupTargetInfo>>(() =>
        {
            var results = new List<CleanupTargetInfo>();
            foreach (var spec in GetSpecs())
            {
                ct.ThrowIfCancellationRequested();
                var (bytes, count) = MeasureDirectory(spec.Path, spec.SearchPattern, ct);
                results.Add(new CleanupTargetInfo(spec.Id, spec.Title, spec.Description, spec.Path, bytes, count));
            }
            return results;
        }, ct);
    }

    public Task<(long FreedBytes, int DeletedFiles)> CleanAsync(IEnumerable<string> targetIds, CancellationToken ct = default)
    {
        var idSet = targetIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Task.Run(() =>
        {
            long freed = 0;
            int deleted = 0;

            foreach (var spec in GetSpecs().Where(s => idSet.Contains(s.Id)))
            {
                ct.ThrowIfCancellationRequested();
                var (f, d) = CleanDirectory(spec.Path, spec.SearchPattern, ct);
                freed += f;
                deleted += d;
            }

            return (freed, deleted);
        }, ct);
    }

    private static EnumerationOptions CreateEnumerationOptions(string pattern) => new()
    {
        RecurseSubdirectories = pattern == "*",
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    private static bool IsSafeDirectory(string dir)
    {
        if (!Directory.Exists(dir)) return false;
        try
        {
            var attrs = File.GetAttributes(dir);
            return (attrs & FileAttributes.ReparsePoint) == 0;
        }
        catch
        {
            return false;
        }
    }

    private static (long Bytes, int Files) MeasureDirectory(string dir, string pattern, CancellationToken ct)
    {
        if (!IsSafeDirectory(dir)) return (0, 0);

        long totalBytes = 0;
        int fileCount = 0;
        try
        {
            var opts = CreateEnumerationOptions(pattern);
            foreach (var file in Directory.EnumerateFiles(dir, pattern, opts))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var info = new FileInfo(file);
                    totalBytes += info.Length;
                    fileCount++;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // Skip locked or vanishing files.
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Ignore access errors.
        }

        return (totalBytes, fileCount);
    }

    private static bool IsSafeChildEntry(string normalizedRoot, FileSystemInfo info)
    {
        try
        {
            info.Refresh();
            if (!info.Exists) return false;
            if ((info.Attributes & FileAttributes.ReparsePoint) != 0 || info.LinkTarget is not null)
            {
                return false;
            }

            var fullPath = Path.GetFullPath(info.FullName);
            if (!fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var current = info is DirectoryInfo d ? d.Parent : ((FileInfo)info).Directory;
            while (current is not null)
            {
                var dirFull = Path.TrimEndingDirectorySeparator(Path.GetFullPath(current.FullName)) + Path.DirectorySeparatorChar;
                if (dirFull.Equals(normalizedRoot, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }

                current.Refresh();
                if (!current.Exists || (current.Attributes & FileAttributes.ReparsePoint) != 0 || current.LinkTarget is not null)
                {
                    return false;
                }

                current = current.Parent;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    private static (long FreedBytes, int DeletedFiles) CleanDirectory(string dir, string pattern, CancellationToken ct)
    {
        if (!IsSafeDirectory(dir)) return (0, 0);

        var normalizedRoot = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)) + Path.DirectorySeparatorChar;
        long freed = 0;
        int deleted = 0;

        try
        {
            var opts = CreateEnumerationOptions(pattern);
            foreach (var file in Directory.EnumerateFiles(dir, pattern, opts))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var info = new FileInfo(file);
                    if (!IsSafeChildEntry(normalizedRoot, info)) continue;
                    var len = info.Length;
                    info.IsReadOnly = false;
                    info.Delete();
                    freed += len;
                    deleted++;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // Skip files currently locked by active processes.
                }
            }

            if (pattern == "*")
            {
                var subOpts = new EnumerationOptions
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = true,
                    AttributesToSkip = FileAttributes.ReparsePoint
                };
                foreach (var sub in Directory.EnumerateDirectories(dir, "*", subOpts).OrderByDescending(p => p.Length))
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        var subInfo = new DirectoryInfo(sub);
                        if (!IsSafeChildEntry(normalizedRoot, subInfo)) continue;
                        if (!Directory.EnumerateFileSystemEntries(sub).Any())
                        {
                            Directory.Delete(sub, recursive: false);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch
                    {
                        // Ignore locked directories.
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Ignore top-level access errors.
        }

        return (freed, deleted);
    }
}
