using System.Globalization;
using System.IO;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Interfaces;
using ApriTweaker.Core.Models;

namespace ApriTweaker.UI.Services;

public sealed record CliOptions
{
    public string? ProfilePath { get; init; }
    public string? PresetId { get; init; }
    public bool RevertAll { get; init; }
    public bool CreateRestorePoint { get; init; }
    public bool Silent { get; init; }
    public bool ShowHelp { get; init; }
    public bool Portable { get; init; }

    public bool HasCliAction =>
        !string.IsNullOrWhiteSpace(ProfilePath)
        || !string.IsNullOrWhiteSpace(PresetId)
        || RevertAll
        || ShowHelp;

    public static bool ShouldRunCli(string[] args)
    {
        return args.Any(a => !string.Equals(a, "--portable", StringComparison.OrdinalIgnoreCase));
    }

    public static bool TryParse(string[] args, out CliOptions options, out string? error)
    {
        string? profilePath = null;
        string? presetId = null;
        var revertAll = false;
        var createRestorePoint = false;
        var silent = false;
        var showHelp = false;
        var portable = false;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            switch (arg.ToLowerInvariant())
            {
                case "--apply-profile":
                    if (profilePath is not null)
                    {
                        options = new CliOptions();
                        error = "Duplicate --apply-profile flag.";
                        return false;
                    }
                    if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || IsOptionToken(args[i + 1]))
                    {
                        options = new CliOptions();
                        error = "Missing file path after --apply-profile.";
                        return false;
                    }
                    profilePath = args[++i];
                    break;
                case "--preset":
                    if (presetId is not null)
                    {
                        options = new CliOptions();
                        error = "Duplicate --preset flag.";
                        return false;
                    }
                    if (i + 1 >= args.Length || string.IsNullOrWhiteSpace(args[i + 1]) || IsOptionToken(args[i + 1]))
                    {
                        options = new CliOptions();
                        error = "Missing preset ID after --preset.";
                        return false;
                    }
                    presetId = args[++i];
                    break;
                case "--revert-all":
                    revertAll = true;
                    break;
                case "--restore-point":
                    createRestorePoint = true;
                    break;
                case "--silent":
                    silent = true;
                    break;
                case "--portable":
                    portable = true;
                    break;
                case "--help":
                case "-h":
                case "/?":
                    showHelp = true;
                    break;
                default:
                    options = new CliOptions();
                    error = $"Unknown argument: {arg}";
                    return false;
            }
        }

        if (revertAll && (!string.IsNullOrWhiteSpace(profilePath) || !string.IsNullOrWhiteSpace(presetId)))
        {
            options = new CliOptions();
            error = "--revert-all cannot be combined with --apply-profile or --preset.";
            return false;
        }

        options = new CliOptions
        {
            ProfilePath = profilePath,
            PresetId = presetId,
            RevertAll = revertAll,
            CreateRestorePoint = createRestorePoint,
            Silent = silent,
            ShowHelp = showHelp,
            Portable = portable
        };
        if (!options.HasCliAction)
        {
            error = "No CLI action specified (use --apply-profile, --preset, --revert-all, or --help).";
            return false;
        }

        error = null;
        return true;
    }

    private static bool IsOptionToken(string candidate) =>
        candidate.StartsWith("--", StringComparison.Ordinal)
        || candidate.Equals("-h", StringComparison.OrdinalIgnoreCase)
        || candidate.Equals("/?", StringComparison.Ordinal);
}

public sealed class CliRunner
{
    private readonly ITweakEngine _engine;
    private readonly IProfileService _profiles;
    private readonly IRestorePointService _restorePoints;
    private readonly IComponentRestartService _componentRestart;

    public CliRunner(
        ITweakEngine engine,
        IProfileService profiles,
        IRestorePointService restorePoints,
        IComponentRestartService componentRestart)
    {
        _engine = engine;
        _profiles = profiles;
        _restorePoints = restorePoints;
        _componentRestart = componentRestart;
    }

    public async Task<int> RunArgsAsync(
        string[] args,
        TextWriter? output = null,
        IReadOnlyList<TweakDefinition>? catalogOverride = null,
        IReadOnlyList<TweakPreset>? presetsOverride = null,
        CancellationToken ct = default)
    {
        var writer = output ?? Console.Out;
        if (!CliOptions.TryParse(args, out var options, out var error))
        {
            await writer.WriteLineAsync($"[ApriTweaker CLI Error] {error}").ConfigureAwait(false);
            await PrintUsageAsync(writer).ConfigureAwait(false);
            return 1;
        }

        return await RunAsync(options, writer, catalogOverride, presetsOverride, ct).ConfigureAwait(false);
    }

    public async Task<int> RunAsync(
        CliOptions options,
        TextWriter? output = null,
        IReadOnlyList<TweakDefinition>? catalogOverride = null,
        IReadOnlyList<TweakPreset>? presetsOverride = null,
        CancellationToken ct = default)
    {
        var writer = output ?? Console.Out;
        if (options.ShowHelp)
        {
            await PrintUsageAsync(writer).ConfigureAwait(false);
            return 0;
        }

        var customDir = Path.Combine(ApriTweaker.Engine.Services.AppDataPaths.GetRootDirectory(), "CustomTweaks");
        var catalog = catalogOverride ?? TweakCatalog.GetAll(customDir);
        var presets = presetsOverride ?? TweakCatalog.GetPresets();
        var catalogById = catalog
            .GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        if (options.RevertAll)
        {
            if (options.CreateRestorePoint && !await TryCreateCliRestorePointAsync(writer, options.Silent, ct).ConfigureAwait(false))
            {
                return 1;
            }

            var results = await _engine.RevertAllBackedUpAsync(catalog, ct: ct).ConfigureAwait(false);
            var okCount = results.Count(r => r.Success);
            var revertedDefs = ResolveSuccessfulDefinitions(results, catalogById);

            await _componentRestart.RestartForTweaksAsync(revertedDefs, ct).ConfigureAwait(false);
            if (!options.Silent)
            {
                await writer.WriteLineAsync($"Reverted {okCount}/{results.Count} backed-up tweaks.").ConfigureAwait(false);
            }
            if (!options.Silent || okCount < results.Count)
            {
                await WriteFailuresAsync(writer, results).ConfigureAwait(false);
            }
            return okCount == results.Count ? 0 : 1;
        }

        var orderedIds = new List<string>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var profileChoices = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(options.ProfilePath))
        {
            if (!File.Exists(options.ProfilePath))
            {
                await writer.WriteLineAsync($"Profile file not found: {options.ProfilePath}").ConfigureAwait(false);
                return 1;
            }

            TweakProfile profile;
            try
            {
                profile = await _profiles.ImportAsync(options.ProfilePath, ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                await writer.WriteLineAsync($"Failed to load profile '{options.ProfilePath}': {ex.Message}").ConfigureAwait(false);
                return 1;
            }

            if (profile.TweakIds is not null)
            {
                foreach (var id in profile.TweakIds)
                {
                    if (!string.IsNullOrWhiteSpace(id) && seenIds.Add(id))
                    {
                        orderedIds.Add(id);
                    }
                }
            }

            if (profile.ChoiceValues is not null)
            {
                foreach (var (id, value) in profile.ChoiceValues)
                {
                    if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(value))
                    {
                        if (seenIds.Add(id)) orderedIds.Add(id);
                        profileChoices[id] = value;
                    }
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(options.PresetId))
        {
            var preset = presets.FirstOrDefault(p => p.Id.Equals(options.PresetId, StringComparison.OrdinalIgnoreCase));
            if (preset is null)
            {
                await writer.WriteLineAsync($"Unknown preset ID: {options.PresetId}").ConfigureAwait(false);
                return 1;
            }
            foreach (var id in preset.TweakIds)
            {
                if (!string.IsNullOrWhiteSpace(id) && seenIds.Add(id))
                {
                    orderedIds.Add(id);
                }
            }
        }

        if (orderedIds.Count == 0)
        {
            await writer.WriteLineAsync("No tweaks selected for CLI execution.").ConfigureAwait(false);
            return 1;
        }

        var unknownIds = orderedIds.Where(id => !catalogById.ContainsKey(id)).OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToList();
        if (unknownIds.Count > 0)
        {
            await writer.WriteLineAsync($"Unknown tweak ID(s): {string.Join(", ", unknownIds)}").ConfigureAwait(false);
            return 1;
        }

        if (options.CreateRestorePoint && !await TryCreateCliRestorePointAsync(writer, options.Silent, ct).ConfigureAwait(false))
        {
            return 1;
        }

        var osBuild = (_engine as ApriTweaker.Engine.Services.TweakEngine)?.CurrentOsBuild ?? Environment.OSVersion.Version.Build;
        var defs = orderedIds.Select(id => catalogById[id]).ToList();
        if (!string.IsNullOrWhiteSpace(options.PresetId))
        {
            defs = defs
                .Where(d => osBuild >= d.MinWindowsBuild && (!d.MaxWindowsBuild.HasValue || osBuild <= d.MaxWindowsBuild.Value))
                .ToList();
        }
        var applyResults = new List<TweakExecutionResult>(defs.Count);
        foreach (var def in defs)
        {
            ct.ThrowIfCancellationRequested();
            var res = profileChoices.TryGetValue(def.Id, out var choiceVal)
                ? await _engine.ApplyWithValueAsync(def, choiceVal, ct).ConfigureAwait(false)
                : await _engine.ApplyAsync(def, ct).ConfigureAwait(false);
            applyResults.Add(res);
        }

        var appliedDefs = ResolveSuccessfulDefinitions(applyResults, catalogById);

        await _componentRestart.RestartForTweaksAsync(appliedDefs, ct).ConfigureAwait(false);

        if (!options.Silent)
        {
            await writer.WriteLineAsync($"Applied {appliedDefs.Count}/{defs.Count} tweaks.").ConfigureAwait(false);
        }
        if (!options.Silent || appliedDefs.Count < defs.Count)
        {
            await WriteFailuresAsync(writer, applyResults).ConfigureAwait(false);
        }

        return appliedDefs.Count == defs.Count ? 0 : 1;
    }

    private async Task<bool> TryCreateCliRestorePointAsync(TextWriter writer, bool silent, CancellationToken ct)
    {
        if (!silent)
        {
            await writer.WriteLineAsync("Creating Windows System Restore Point...").ConfigureAwait(false);
        }
        var (rpOk, rpMsg) = await _restorePoints.CreateRestorePointAsync(
            $"ApriTweaker CLI {DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)}",
            ct).ConfigureAwait(false);
        if (!silent || !rpOk)
        {
            await writer.WriteLineAsync(rpMsg).ConfigureAwait(false);
        }
        return rpOk;
    }

    private static async Task WriteFailuresAsync(TextWriter writer, IReadOnlyList<TweakExecutionResult> results)
    {
        foreach (var failed in results.Where(r => !r.Success))
        {
            await writer.WriteLineAsync($"  FAILED [{failed.TweakId}]: {failed.Message}").ConfigureAwait(false);
        }
    }

    private static List<TweakDefinition> ResolveSuccessfulDefinitions(
        IReadOnlyList<TweakExecutionResult> results,
        Dictionary<string, TweakDefinition> byId)
    {
        var succeededIds = results
            .Where(r => r.Success && byId.ContainsKey(r.TweakId))
            .Select(r => r.TweakId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return succeededIds.Select(id => byId[id]).ToList();
    }

    private static async Task PrintUsageAsync(TextWriter writer)
    {
        await writer.WriteLineAsync("ApriTweaker CLI Usage:").ConfigureAwait(false);
        await writer.WriteLineAsync("  ApriTweaker.exe --apply-profile <file.json> [--restore-point] [--silent]").ConfigureAwait(false);
        await writer.WriteLineAsync("  ApriTweaker.exe --preset <preset-id> [--restore-point] [--silent]").ConfigureAwait(false);
        await writer.WriteLineAsync("  ApriTweaker.exe --revert-all [--silent]").ConfigureAwait(false);
    }
}
