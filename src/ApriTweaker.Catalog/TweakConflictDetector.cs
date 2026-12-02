using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;

namespace ApriTweaker.Catalog;

public enum TweakConflictKind
{
    SharedRegistryTarget,
    SemanticOverlap
}

public sealed record TweakConflictInfo(
    string FirstTweakId,
    string SecondTweakId,
    TweakConflictKind Kind,
    string ReasonRu,
    string ReasonEn);

public static class TweakConflictDetector
{
    private static readonly (string FirstId, string SecondId, string ReasonRu, string ReasonEn)[] SemanticRules =
    [
        (
            "perf-disable-hibernation",
            "perf-disable-fast-startup",
            "Отключение гибернации автоматически выключает Fast Startup; откат гибернации может снова включить Fast Startup.",
            "Disabling hibernation implicitly turns off Fast Startup; reverting hibernation may re-enable Fast Startup."
        ),
        (
            "perf-disable-superfetch-registry",
            "svc-disable-sysmain",
            "Оба твика управляют SysMain/Superfetch: параметр реестра EnableSuperfetch устарел, используйте отключение службы SysMain.",
            "Both tweaks target SysMain/Superfetch: the EnableSuperfetch registry value is deprecated; prefer disabling the SysMain service."
        ),
        (
            "privacy-disable-explorer-search-history",
            "debloat-disable-start-webview2",
            "Оба твика задают DisableSearchBoxSuggestions = 1 (HKCU и HKLM); политика HKLM имеет приоритет при откате.",
            "Both tweaks set DisableSearchBoxSuggestions = 1 (HKCU and HKLM); the HKLM policy overrides HKCU on revert."
        ),
        (
            "perf-disable-game-dvr",
            "perf-disable-fullscreen-optimizations",
            "Оба твика изменяют параметры в ветке HKCU\\System\\GameConfigStore.",
            "Both tweaks modify settings under HKCU\\System\\GameConfigStore."
        )
    ];

    public static IReadOnlyList<TweakConflictInfo> FindConflicts(IEnumerable<TweakDefinition> catalog)
    {
        var list = catalog.ToList();
        var conflicts = new List<TweakConflictInfo>();
        var seenPairs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var byRegTarget = new Dictionary<string, List<(TweakDefinition Tweak, RegistryOperation Op)>>(StringComparer.OrdinalIgnoreCase);
        foreach (var tweak in list)
        {
            foreach (var reg in tweak.Operations.OfType<RegistryOperation>())
            {
                var key = $"{reg.Hive}|{reg.View}|{reg.SubKey.TrimStart('\\')}|{reg.ValueName}";
                if (!byRegTarget.TryGetValue(key, out var bucket))
                {
                    bucket = [];
                    byRegTarget[key] = bucket;
                }
                bucket.Add((tweak, reg));
            }
        }

        foreach (var (target, entries) in byRegTarget)
        {
            if (entries.Count < 2) continue;
            for (var i = 0; i < entries.Count; i++)
            {
                for (var j = i + 1; j < entries.Count; j++)
                {
                    var a = entries[i];
                    var b = entries[j];
                    if (string.Equals(a.Tweak.Id, b.Tweak.Id, StringComparison.OrdinalIgnoreCase)) continue;
                    var pairKey = MakePairKey(a.Tweak.Id, b.Tweak.Id);
                    if (!seenPairs.Add(pairKey)) continue;

                    conflicts.Add(new TweakConflictInfo(
                        a.Tweak.Id,
                        b.Tweak.Id,
                        TweakConflictKind.SharedRegistryTarget,
                        $"Оба твика изменяют один параметр реестра ({a.Op.Hive}\\{a.Op.SubKey}\\{a.Op.ValueName}).",
                        $"Both tweaks modify the same registry value ({a.Op.Hive}\\{a.Op.SubKey}\\{a.Op.ValueName})."));
                }
            }
        }

        var byId = list.GroupBy(t => t.Id, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        foreach (var (first, second, ru, en) in SemanticRules)
        {
            if (!byId.ContainsKey(first) || !byId.ContainsKey(second)) continue;
            var pairKey = MakePairKey(first, second);
            if (!seenPairs.Add(pairKey)) continue;
            conflicts.Add(new TweakConflictInfo(first, second, TweakConflictKind.SemanticOverlap, ru, en));
        }

        return conflicts;
    }

    public static IReadOnlyList<TweakConflictInfo> FindConflictsForTarget(
        TweakDefinition target,
        IEnumerable<TweakDefinition> otherTweaks)
    {
        var all = otherTweaks.Where(t => !string.Equals(t.Id, target.Id, StringComparison.OrdinalIgnoreCase)).ToList();
        all.Add(target);
        return FindConflicts(all)
            .Where(c => string.Equals(c.FirstTweakId, target.Id, StringComparison.OrdinalIgnoreCase)
                     || string.Equals(c.SecondTweakId, target.Id, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static string MakePairKey(string a, string b) =>
        string.Compare(a, b, StringComparison.OrdinalIgnoreCase) <= 0
            ? $"{a}|{b}".ToLowerInvariant()
            : $"{b}|{a}".ToLowerInvariant();
}
