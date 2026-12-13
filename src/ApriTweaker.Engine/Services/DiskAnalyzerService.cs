using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Engine.Services;

/// <summary>
/// Fast asynchronous folder size analyzer with strict reparse-point loop protection.
/// </summary>
public sealed class DiskAnalyzerService : IDiskAnalyzerService
{
    private static readonly EnumerationOptions SafeFileEnum = new()
    {
        RecurseSubdirectories = true,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    private static readonly EnumerationOptions SafeTopDirEnum = new()
    {
        RecurseSubdirectories = false,
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    public Task<IReadOnlyList<DiskFolderEntry>> AnalyzeTopFoldersAsync(string rootPath, int maxResults = 25, CancellationToken ct = default)
    {
        return Task.Run<IReadOnlyList<DiskFolderEntry>>(() =>
        {
            if (string.IsNullOrWhiteSpace(rootPath) || !Directory.Exists(rootPath))
                return [];

            var rawList = new List<(string Path, string Name, long Size, int Files)>();
            long totalMeasured = 0;

            IEnumerable<string> subDirs;
            try
            {
                subDirs = Directory.EnumerateDirectories(rootPath, "*", SafeTopDirEnum).ToList();
            }
            catch
            {
                return [];
            }

            foreach (var dir in subDirs)
            {
                ct.ThrowIfCancellationRequested();
                if (IsReparsePoint(dir)) continue;

                var (size, count) = MeasureDirectoryRecursive(dir, ct);
                totalMeasured += size;
                rawList.Add((dir, Path.GetFileName(dir), size, count));
            }

            var denom = Math.Max(1L, totalMeasured);
            return rawList
                .OrderByDescending(x => x.Size)
                .Take(Math.Max(1, maxResults))
                .Select(x => new DiskFolderEntry(
                    x.Path,
                    string.IsNullOrWhiteSpace(x.Name) ? x.Path : x.Name,
                    x.Size,
                    Math.Round(x.Size * 100.0 / denom, 1),
                    x.Files))
                .ToList();
        }, ct);
    }

    private static (long Bytes, int Files) MeasureDirectoryRecursive(string dir, CancellationToken ct)
    {
        long bytes = 0;
        int files = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(dir, "*", SafeFileEnum))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var fi = new FileInfo(file);
                    if ((fi.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    bytes += fi.Length;
                    files++;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    // Skip locked/inaccessible files
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch
        {
            // Ignore restricted folders
        }
        return (bytes, files);
    }

    private static bool IsReparsePoint(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch
        {
            return true;
        }
    }
}
