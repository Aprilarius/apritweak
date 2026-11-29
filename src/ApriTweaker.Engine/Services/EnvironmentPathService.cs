using Microsoft.Win32;

namespace ApriTweaker.Engine.Services;

public sealed record PathEntryInfo(
    string RawPath,
    string ScopeLabel,
    EnvironmentVariableTarget Target,
    bool ExistsOnDisk);

public sealed class EnvironmentPathService
{
    private readonly Func<EnvironmentVariableTarget, string?> _readRawPath;
    private readonly Action<EnvironmentVariableTarget, string> _writeRawPath;
    private readonly Func<string, bool> _dirExists;
    private readonly Lock _gate = new();

    public EnvironmentPathService(
        Func<EnvironmentVariableTarget, string?>? readRawPath = null,
        Action<EnvironmentVariableTarget, string>? writeRawPath = null,
        Func<string, bool>? dirExists = null)
    {
        _readRawPath = readRawPath ?? ReadRegistryPathUnexpanded;
        _writeRawPath = writeRawPath ?? WriteRegistryPathExpandable;
        _dirExists = dirExists ?? DefaultDirExists;
    }

    public IReadOnlyList<PathEntryInfo> GetAllEntries()
    {
        lock (_gate)
        {
            var list = new List<PathEntryInfo>();
            Collect(EnvironmentVariableTarget.User, "User", list);
            Collect(EnvironmentVariableTarget.Machine, "System", list);
            return list;
        }
    }

    public void AddEntry(string path, EnvironmentVariableTarget target)
    {
        var normalized = Path.TrimEndingDirectorySeparator(path.Trim().Trim('"'));
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Путь не может быть пустым.", nameof(path));
        }
        if (normalized.Contains(';') || normalized.Any(char.IsControl))
        {
            throw new ArgumentException("Путь содержит недопустимые символы (';' или управляющие символы).", nameof(path));
        }

        lock (_gate)
        {
            var items = Split(_readRawPath(target)).ToList();
            if (items.Any(i => string.Equals(Path.TrimEndingDirectorySeparator(i.Trim('"')), normalized, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            items.Add(normalized);
            _writeRawPath(target, string.Join(";", items));
        }
    }

    public bool RemoveEntry(string rawPath, EnvironmentVariableTarget target)
    {
        lock (_gate)
        {
            var original = Split(_readRawPath(target)).ToList();
            var items = original
                .Where(i => !string.Equals(i, rawPath, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (items.Count == original.Count)
            {
                return false;
            }
            _writeRawPath(target, string.Join(";", items));
            return true;
        }
    }

    public int CleanDeadEntries(EnvironmentVariableTarget target)
    {
        lock (_gate)
        {
            var items = Split(_readRawPath(target)).ToList();
            var alive = items.Where(ShouldKeepDuringClean).ToList();
            var removed = items.Count - alive.Count;
            if (removed > 0)
            {
                _writeRawPath(target, string.Join(";", alive));
            }
            return removed;
        }
    }

    private bool ShouldKeepDuringClean(string rawEntry)
    {
        var unquoted = rawEntry.Trim().Trim('"');
        if (unquoted.StartsWith(@"\\", StringComparison.Ordinal))
        {
            // Never delete offline UNC shares during dead-path cleanup.
            return true;
        }

        var expanded = Environment.ExpandEnvironmentVariables(unquoted);
        if (expanded.Contains('%'))
        {
            // Preserve entries referencing environment variables that may exist only at runtime/session.
            return true;
        }

        return _dirExists(unquoted);
    }

    private static bool DefaultDirExists(string rawPath)
    {
        var unquoted = rawPath.Trim().Trim('"');
        if (unquoted.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return false;
        }
        var expanded = Environment.ExpandEnvironmentVariables(unquoted);
        return Directory.Exists(expanded);
    }

    private void Collect(EnvironmentVariableTarget target, string label, List<PathEntryInfo> output)
    {
        foreach (var entry in Split(_readRawPath(target)))
        {
            output.Add(new PathEntryInfo(entry, label, target, _dirExists(entry)));
        }
    }

    private static (RegistryHive Hive, string SubKey) GetRegistryLocation(EnvironmentVariableTarget target) => target switch
    {
        EnvironmentVariableTarget.User => (RegistryHive.CurrentUser, @"Environment"),
        EnvironmentVariableTarget.Machine => (RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Environment"),
        _ => throw new ArgumentOutOfRangeException(nameof(target), target, null)
    };

    private static string? ReadRegistryPathUnexpanded(EnvironmentVariableTarget target)
    {
        var (hive, subKey) = GetRegistryLocation(target);
        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var key = baseKey.OpenSubKey(subKey, writable: false);
        return key?.GetValue("Path", null, RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString();
    }

    private static void WriteRegistryPathExpandable(EnvironmentVariableTarget target, string value)
    {
        var (hive, subKey) = GetRegistryLocation(target);
        using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
        using var key = baseKey.CreateSubKey(subKey, writable: true)
            ?? throw new InvalidOperationException($"Не удалось открыть ключ реестра для {target} PATH.");
        key.SetValue("Path", value, RegistryValueKind.ExpandString);

        ExplorerHelper.NotifyShellSettingsChanged();
    }

    private static IEnumerable<string> Split(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) yield break;
        foreach (var part in raw.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = part.Trim();
            if (!string.IsNullOrWhiteSpace(p)) yield return p;
        }
    }
}
