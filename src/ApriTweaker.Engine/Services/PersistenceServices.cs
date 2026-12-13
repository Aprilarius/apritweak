using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Engine.Services;

public static class AppDataPaths
{
    private static readonly object Sync = new();
    private static bool _initialized;
    private static bool _isPortable;
    private static bool _portableFallbackOccurred;
    private static string? _resolvedRoot;

    public static bool IsPortable
    {
        get
        {
            EnsureInitialized();
            return _isPortable;
        }
    }

    public static bool PortableFallbackOccurred
    {
        get
        {
            EnsureInitialized();
            return _portableFallbackOccurred;
        }
    }

    public static void Initialize(bool forcePortable = false, string? baseDirectoryOverride = null)
    {
        lock (Sync)
        {
            var baseDir = string.IsNullOrWhiteSpace(baseDirectoryOverride)
                ? AppContext.BaseDirectory
                : baseDirectoryOverride;

            // MSIX packages live in read-only WindowsApps; route directly to LocalAppData without fallback warning.
            var isPackagedReadOnly = string.IsNullOrWhiteSpace(baseDirectoryOverride) && AppBuildInfo.IsPackagedApp;

            var wantPortable = !isPackagedReadOnly
                && (forcePortable
                    || (!string.IsNullOrWhiteSpace(baseDir) && File.Exists(Path.Combine(baseDir, "portable.flag"))));

            _portableFallbackOccurred = false;
            if (wantPortable && !string.IsNullOrWhiteSpace(baseDir))
            {
                var portableRoot = Path.Combine(baseDir, "Data");
                if (TryVerifyWritableDirectory(portableRoot))
                {
                    _isPortable = true;
                    _resolvedRoot = portableRoot;
                    _initialized = true;
                    return;
                }

                _portableFallbackOccurred = true;
            }

            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            _isPortable = false;
            _resolvedRoot = Path.Combine(localAppData, "ApriTweaker");
            _initialized = true;
        }
    }

    public static void ResetForTesting()
    {
        lock (Sync)
        {
            _initialized = false;
            _isPortable = false;
            _portableFallbackOccurred = false;
            _resolvedRoot = null;
        }
    }

    public static string GetRootDirectory()
    {
        EnsureInitialized();
        return _resolvedRoot!;
    }

    private static void EnsureInitialized()
    {
        if (_initialized) return;
        Initialize(forcePortable: false);
    }

    private static bool TryVerifyWritableDirectory(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            var probe = Path.Combine(dir, $".write-probe-{Guid.NewGuid():N}.tmp");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

internal static class AtomicJsonHelper
{
    internal static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    public static async Task WriteAllTextAtomicAsync(string filePath, string content, CancellationToken ct)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await File.WriteAllTextAsync(tempPath, content, Utf8NoBom, ct).ConfigureAwait(false);
            File.Move(tempPath, filePath, overwrite: true);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Ignore temp cleanup failure
            }
        }
    }

    public static void WriteAllTextAtomic(string filePath, string content)
    {
        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(tempPath, content, Utf8NoBom);
            File.Move(tempPath, filePath, overwrite: true);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Ignore temp cleanup failure
            }
        }
    }

    public static async Task<string> ReadAllTextWithRetryAsync(string filePath, CancellationToken ct)
    {
        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await File.ReadAllTextAsync(filePath, Encoding.UTF8, ct).ConfigureAwait(false);
            }
            catch (IOException) when (attempt < maxAttempts)
            {
                await Task.Delay(attempt * 40, ct).ConfigureAwait(false);
            }
        }
    }

    public static void QuarantineCorruptFile(string filePath)
    {
        try
        {
            if (!File.Exists(filePath)) return;
            var corruptPath = $"{filePath}.corrupt.{DateTime.UtcNow:yyyyMMddHHmmss}.bak";
            File.Move(filePath, corruptPath, overwrite: true);
        }
        catch
        {
            // Best-effort preservation only
        }
    }
}

public sealed class JsonBackupStore : IBackupStore, IDisposable
{
    private readonly string _backupDir;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = JsonDefaults.IndentedWithEnums;

    public JsonBackupStore(string? rootDirectory = null)
    {
        var root = rootDirectory ?? AppDataPaths.GetRootDirectory();
        _backupDir = Path.Combine(root, "Backups");
    }

    public async Task<TweakBackupRecord?> GetBackupAsync(string tweakId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var path = await ResolveExistingPathAsync(tweakId, ct).ConfigureAwait(false) ?? GetFilePath(tweakId);
            if (!File.Exists(path)) return null;
            var json = await File.ReadAllTextAsync(path, Encoding.UTF8, ct).ConfigureAwait(false);
            try
            {
                return JsonSerializer.Deserialize<TweakBackupRecord>(json, JsonOptions);
            }
            catch (JsonException)
            {
                AtomicJsonHelper.QuarantineCorruptFile(path);
                return null;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<TweakBackupRecord>> GetAllBackupsAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (!Directory.Exists(_backupDir)) return [];
            var result = new List<TweakBackupRecord>();
            foreach (var file in Directory.EnumerateFiles(_backupDir, "*.json"))
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var json = await File.ReadAllTextAsync(file, Encoding.UTF8, ct).ConfigureAwait(false);
                    var record = JsonSerializer.Deserialize<TweakBackupRecord>(json, JsonOptions);
                    if (record is not null)
                    {
                        result.Add(record);
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (JsonException)
                {
                    AtomicJsonHelper.QuarantineCorruptFile(file);
                }
                catch
                {
                    // Skip unreadable individual backup files rather than breaking all history.
                }
            }
            return result.OrderByDescending(r => r.CapturedAtUtc).ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveBaselineIfMissingAsync(TweakBackupRecord record, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(_backupDir);
            if (await ResolveExistingPathAsync(record.TweakId, ct).ConfigureAwait(false) is not null) return;

            var path = GetFilePath(record.TweakId);
            var json = JsonSerializer.Serialize(record, JsonOptions);
            await AtomicJsonHelper.WriteAllTextAtomicAsync(path, json, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RemoveBackupAsync(string tweakId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var existing = await ResolveExistingPathAsync(tweakId, ct).ConfigureAwait(false);
            if (existing is not null && File.Exists(existing))
            {
                File.Delete(existing);
            }

            var hashed = GetFilePath(tweakId);
            if (File.Exists(hashed))
            {
                File.Delete(hashed);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<string?> ResolveExistingPathAsync(string tweakId, CancellationToken ct)
    {
        var hashedPath = GetFilePath(tweakId);
        if (File.Exists(hashedPath)) return hashedPath;

        var legacyPath = GetLegacyFilePath(tweakId);
        if (File.Exists(legacyPath))
        {
            try
            {
                var json = await File.ReadAllTextAsync(legacyPath, Encoding.UTF8, ct).ConfigureAwait(false);
                var rec = JsonSerializer.Deserialize<TweakBackupRecord>(json, JsonOptions);
                if (rec is not null && string.Equals(rec.TweakId, tweakId, StringComparison.OrdinalIgnoreCase))
                {
                    return legacyPath;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (JsonException)
            {
                AtomicJsonHelper.QuarantineCorruptFile(legacyPath);
                return null;
            }
            catch
            {
                return null;
            }
        }
        return null;
    }

    public void Dispose() => _gate.Dispose();

    private string GetFilePath(string tweakId)
    {
        var safeName = SanitizeId(tweakId);
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(tweakId.ToLowerInvariant())))[..8];
        return Path.Combine(_backupDir, $"{safeName}_{hash}.json");
    }

    private string GetLegacyFilePath(string tweakId) =>
        Path.Combine(_backupDir, $"{SanitizeId(tweakId)}.json");

    private static string SanitizeId(string tweakId) =>
        string.Concat(tweakId.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
}

public sealed class JsonAuditLogger : IAuditLogger, IDisposable
{
    private readonly string _logFile;
    private readonly SemaphoreSlim _gate = new(1, 1);

    private static readonly JsonSerializerOptions JsonOptions = JsonDefaults.IndentedWithEnums;

    public JsonAuditLogger(string? rootDirectory = null)
    {
        var root = rootDirectory ?? AppDataPaths.GetRootDirectory();
        _logFile = Path.Combine(root, "AuditLog", "audit-log.json");
    }

    public async Task LogAsync(AuditLogEntry entry, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var entries = await ReadInternalAsync(throwOnIoError: true, ct).ConfigureAwait(false);
            entries.Insert(0, entry);
            if (entries.Count > 2000)
            {
                entries.RemoveRange(2000, entries.Count - 2000);
            }

            var json = JsonSerializer.Serialize(entries, JsonOptions);
            await AtomicJsonHelper.WriteAllTextAtomicAsync(_logFile, json, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<AuditLogEntry>> GetEntriesAsync(int maxCount = 500, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var entries = await ReadInternalAsync(throwOnIoError: false, ct).ConfigureAwait(false);
            return entries.Take(maxCount).ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (File.Exists(_logFile))
            {
                File.Delete(_logFile);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<AuditLogEntry>> ReadInternalAsync(bool throwOnIoError, CancellationToken ct)
    {
        if (!File.Exists(_logFile)) return [];
        try
        {
            var json = await AtomicJsonHelper.ReadAllTextWithRetryAsync(_logFile, ct).ConfigureAwait(false);
            return JsonSerializer.Deserialize<List<AuditLogEntry>>(json, JsonOptions) ?? [];
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException)
        {
            AtomicJsonHelper.QuarantineCorruptFile(_logFile);
            return [];
        }
        catch (IOException) when (throwOnIoError)
        {
            throw;
        }
        catch
        {
            return [];
        }
    }

    public void Dispose() => _gate.Dispose();
}

public sealed class JsonProfileService : IProfileService
{
    private static readonly JsonSerializerOptions JsonOptions = JsonDefaults.IndentedWithEnums;

    public async Task ExportAsync(string filePath, TweakProfile profile, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(profile, JsonOptions);
        await AtomicJsonHelper.WriteAllTextAtomicAsync(filePath, json, ct).ConfigureAwait(false);
    }

    public async Task<TweakProfile> ImportAsync(string filePath, CancellationToken ct = default)
    {
        var json = await File.ReadAllTextAsync(filePath, Encoding.UTF8, ct).ConfigureAwait(false);
        var profile = JsonSerializer.Deserialize<TweakProfile>(json, JsonOptions)
            ?? throw new InvalidDataException("Invalid ApriTweaker profile JSON.");
        profile.TweakIds ??= [];
        return profile;
    }
}

public sealed class JsonFavoritesStore
{
    private readonly string _filePath;
    private readonly Lock _gate = new();

    public JsonFavoritesStore(string? rootDirectory = null)
    {
        var root = rootDirectory ?? AppDataPaths.GetRootDirectory();
        _filePath = Path.Combine(root, "favorites.json");
    }

    public HashSet<string> LoadFavoriteIds()
    {
        lock (_gate)
        {
            try
            {
                if (!File.Exists(_filePath)) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var json = File.ReadAllText(_filePath, Encoding.UTF8);
                var list = JsonSerializer.Deserialize<List<string>>(json) ?? [];
                return new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
            }
            catch (JsonException)
            {
                AtomicJsonHelper.QuarantineCorruptFile(_filePath);
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    public void SaveFavoriteIds(IEnumerable<string> ids)
    {
        lock (_gate)
        {
            try
            {
                var ordered = ids.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
                var json = JsonSerializer.Serialize(ordered, JsonDefaults.Indented);
                AtomicJsonHelper.WriteAllTextAtomic(_filePath, json);
            }
            catch
            {
                // Ignore transient write errors cleanly
            }
        }
    }
}

public sealed class JsonDesiredStateStore : IDesiredStateStore, IDisposable
{
    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public JsonDesiredStateStore(string? rootDirectory = null)
    {
        var root = rootDirectory ?? AppDataPaths.GetRootDirectory();
        _filePath = Path.Combine(root, "desired-state.json");
    }

    public async Task<IReadOnlySet<string>> GetDesiredIdsAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            return await ReadInternalAsync(throwOnIoError: false, ct).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task MarkAppliedAsync(string tweakId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var set = await ReadInternalAsync(throwOnIoError: true, ct).ConfigureAwait(false);
            if (set.Add(tweakId))
            {
                await WriteInternalAsync(set, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task UnmarkAsync(string tweakId, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var set = await ReadInternalAsync(throwOnIoError: true, ct).ConfigureAwait(false);
            if (set.Remove(tweakId))
            {
                await WriteInternalAsync(set, ct).ConfigureAwait(false);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ClearAsync(CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<HashSet<string>> ReadInternalAsync(bool throwOnIoError, CancellationToken ct)
    {
        if (!File.Exists(_filePath))
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            var json = await AtomicJsonHelper.ReadAllTextWithRetryAsync(_filePath, ct).ConfigureAwait(false);
            var list = JsonSerializer.Deserialize<List<string>>(json, JsonDefaults.Indented) ?? [];
            return new HashSet<string>(list, StringComparer.OrdinalIgnoreCase);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException)
        {
            AtomicJsonHelper.QuarantineCorruptFile(_filePath);
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
        catch (IOException) when (throwOnIoError)
        {
            throw;
        }
        catch
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private async Task WriteInternalAsync(HashSet<string> ids, CancellationToken ct)
    {
        var ordered = ids.OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToList();
        var json = JsonSerializer.Serialize(ordered, JsonDefaults.Indented);
        await AtomicJsonHelper.WriteAllTextAtomicAsync(_filePath, json, ct).ConfigureAwait(false);
    }

    public void Dispose() => _gate.Dispose();
}
