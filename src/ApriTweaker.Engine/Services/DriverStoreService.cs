using System.Globalization;
using System.Text.RegularExpressions;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Engine.Services;

public sealed partial class DriverStoreService : IDriverStoreService
{
    [GeneratedRegex(@"\d+(\.\d+){1,3}", RegexOptions.CultureInvariant)]
    private static partial Regex VersionRegex();

    private readonly ICommandRunner _runner;

    public DriverStoreService(ICommandRunner runner)
    {
        _runner = runner;
    }

    public async Task<IReadOnlyList<DriverPackageInfo>> GetThirdPartyDriversAsync(CancellationToken ct = default)
    {
        var (code, stdout, _) = await _runner.RunExecutableAsync("pnputil.exe", ["/enum-drivers"], ct: ct).ConfigureAwait(false);
        if (code != 0 || string.IsNullOrWhiteSpace(stdout)) return [];
        return ParsePnpUtilOutput(stdout);
    }

    public static IReadOnlyList<DriverPackageInfo> ParsePnpUtilOutput(string output)
    {
        if (string.IsNullOrWhiteSpace(output)) return [];

        var rawEntries = new List<(string Pub, string Orig, string Prov, string Class, string Ver, DateOnly? Date)>();
        string? pub = null, orig = null, prov = null, cls = null, ver = null;
        DateOnly? date = null;

        void FlushCurrent()
        {
            if (!string.IsNullOrWhiteSpace(pub) && SecurityGuard.IsValidOemInfName(pub))
            {
                rawEntries.Add((
                    pub.Trim(),
                    orig?.Trim() ?? "—",
                    prov?.Trim() ?? "—",
                    cls?.Trim() ?? "—",
                    ver?.Trim() ?? "—",
                    date));
            }
            pub = orig = prov = cls = ver = null;
            date = null;
        }

        foreach (var rawLine in output.Split(["\r\n", "\n"], StringSplitOptions.None))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrWhiteSpace(line))
            {
                FlushCurrent();
                continue;
            }

            var colon = line.IndexOf(':');
            if (colon <= 0) continue;

            var key = line[..colon].Trim();
            var value = line[(colon + 1)..].Trim();

            if (key.Contains("Published Name", StringComparison.OrdinalIgnoreCase)
                || key.Contains("Опубликованное имя", StringComparison.OrdinalIgnoreCase))
            {
                if (pub is not null) FlushCurrent();
                pub = value;
            }
            else if (key.Contains("Original Name", StringComparison.OrdinalIgnoreCase)
                || key.Contains("Исходное имя", StringComparison.OrdinalIgnoreCase))
            {
                orig = value;
            }
            else if (key.Contains("Provider Name", StringComparison.OrdinalIgnoreCase)
                || key.Contains("Имя поставщика", StringComparison.OrdinalIgnoreCase))
            {
                prov = value;
            }
            else if (key.Contains("Class Name", StringComparison.OrdinalIgnoreCase)
                || key.Contains("Имя класса", StringComparison.OrdinalIgnoreCase))
            {
                cls = value;
            }
            else if (key.Contains("Driver Version", StringComparison.OrdinalIgnoreCase)
                || key.Contains("Версия драйвера", StringComparison.OrdinalIgnoreCase))
            {
                var parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2)
                {
                    if (DateOnly.TryParseExact(parts[0], ["MM/dd/yyyy", "dd.MM.yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDate))
                    {
                        date = parsedDate;
                    }
                    ver = parts[^1];
                }
                else
                {
                    ver = value;
                }
            }
        }
        FlushCurrent();

        // Mark outdated duplicates within same (OriginalName, ProviderName, ClassName)
        var groups = rawEntries.GroupBy(e => $"{e.Orig}|{e.Prov}|{e.Class}", StringComparer.OrdinalIgnoreCase);
        var outdatedSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var group in groups)
        {
            var ordered = group
                .OrderByDescending(e => ParseVersionSortable(e.Ver))
                .ThenByDescending(e => e.Date ?? DateOnly.MinValue)
                .ToList();

            for (var i = 1; i < ordered.Count; i++)
            {
                outdatedSet.Add(ordered[i].Pub);
            }
        }

        return rawEntries
            .Select(e => new DriverPackageInfo(
                e.Pub,
                e.Orig,
                e.Prov,
                e.Class,
                e.Ver,
                e.Date,
                outdatedSet.Contains(e.Pub)))
            .OrderByDescending(d => d.IsOutdatedDuplicate)
            .ThenBy(d => d.ProviderName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(d => d.PublishedName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Version ParseVersionSortable(string version)
    {
        var m = VersionRegex().Match(version ?? string.Empty);
        if (m.Success && Version.TryParse(m.Value, out var parsed))
        {
            return parsed;
        }
        return new Version(0, 0, 0, 0);
    }

    public async Task<(bool Success, string Message)> DeleteDriverAsync(string publishedName, CancellationToken ct = default)
    {
        if (!SecurityGuard.IsValidOemInfName(publishedName))
        {
            return (false, $"Invalid driver package name: {publishedName}");
        }

        // Deliberately omit /force so Windows protects currently active in-use drivers.
        var (code, stdout, stderr) = await _runner.RunExecutableAsync(
            "pnputil.exe",
            ["/delete-driver", publishedName.Trim()],
            ct: ct).ConfigureAwait(false);

        var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
        return code == 0
            ? (true, $"Removed driver package {publishedName}.")
            : (false, $"Failed to remove {publishedName} (exit {code}): {detail}");
    }

    public async Task<(bool Success, string Message)> ExportAllDriversAsync(string targetDirectory, Action<CommandOutputLine>? onOutput = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(targetDirectory) || targetDirectory.IndexOfAny(['\r', '\n', '\0', '"']) >= 0)
        {
            return (false, "Invalid target directory.");
        }

        Directory.CreateDirectory(targetDirectory);
        var (code, stdout, stderr) = await _runner.RunExecutableAsync(
            "pnputil.exe",
            ["/export-driver", "*", targetDirectory],
            onOutput,
            ct).ConfigureAwait(false);

        var detail = !string.IsNullOrWhiteSpace(stderr) ? stderr : stdout;
        return code == 0
            ? (true, $"Drivers exported to {targetDirectory}.")
            : (false, $"Driver export failed (exit {code}): {detail}");
    }
}
