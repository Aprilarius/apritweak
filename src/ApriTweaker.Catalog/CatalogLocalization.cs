using System.Reflection;
using System.Text.Json;
using ApriTweaker.Core.Models;
using ApriTweaker.Core.Services;

namespace ApriTweaker.Catalog;

public static class CatalogLocalization
{
    private sealed class CatalogTranslationBundle
    {
        public Dictionary<string, LocalizedTweakText> Tweaks { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, LocalizedPresetText> Presets { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, LocalizedPresetText> DnsProviders { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, LocalizedFeatureText> OptionalFeatures { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> WingetCategories { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> WingetDescriptions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    public sealed record LocalizedTweakText(
        string Title,
        string Description,
        string Subcategory,
        string? Details = null);

    private sealed class LocalizedPresetText
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    private sealed class LocalizedFeatureText
    {
        public string DisplayName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    private static readonly Lazy<CatalogTranslationBundle> EnglishBundle = new(LoadEnglishBundle);

    private static CatalogTranslationBundle LoadEnglishBundle()
    {
        var asm = Assembly.GetExecutingAssembly();
        var resourceName = asm.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("CatalogLocalization.en.json", StringComparison.OrdinalIgnoreCase));
        if (resourceName is null)
        {
            return new CatalogTranslationBundle();
        }
        using var stream = asm.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return new CatalogTranslationBundle();
        }

        var parsed = JsonSerializer.Deserialize<CatalogTranslationBundle>(stream, JsonDefaults.CaseInsensitive);
        if (parsed is null)
        {
            return new CatalogTranslationBundle();
        }

        return new CatalogTranslationBundle
        {
            Tweaks = new Dictionary<string, LocalizedTweakText>(parsed.Tweaks, StringComparer.OrdinalIgnoreCase),
            Presets = new Dictionary<string, LocalizedPresetText>(parsed.Presets, StringComparer.OrdinalIgnoreCase),
            DnsProviders = new Dictionary<string, LocalizedPresetText>(parsed.DnsProviders, StringComparer.OrdinalIgnoreCase),
            OptionalFeatures = new Dictionary<string, LocalizedFeatureText>(parsed.OptionalFeatures, StringComparer.OrdinalIgnoreCase),
            WingetCategories = new Dictionary<string, string>(parsed.WingetCategories, StringComparer.OrdinalIgnoreCase),
            WingetDescriptions = new Dictionary<string, string>(parsed.WingetDescriptions, StringComparer.OrdinalIgnoreCase)
        };
    }

    public static LocalizedTweakText GetTweakText(TweakDefinition definition, string languageCode)
    {
        if (IsEnglish(languageCode) && EnglishBundle.Value.Tweaks.TryGetValue(definition.Id, out var text))
        {
            return new LocalizedTweakText(
                !string.IsNullOrWhiteSpace(text.Title) ? text.Title : definition.Title,
                !string.IsNullOrWhiteSpace(text.Description) ? text.Description : definition.Description,
                !string.IsNullOrWhiteSpace(text.Subcategory) ? text.Subcategory : definition.Subcategory,
                !string.IsNullOrWhiteSpace(text.Details) ? text.Details : definition.Details);
        }
        return new LocalizedTweakText(definition.Title, definition.Description, definition.Subcategory, definition.Details);
    }

    public static TweakPreset LocalizePreset(TweakPreset preset, string languageCode)
    {
        if (IsEnglish(languageCode) && EnglishBundle.Value.Presets.TryGetValue(preset.Id, out var loc))
        {
            return preset with
            {
                Name = !string.IsNullOrWhiteSpace(loc.Name) ? loc.Name : preset.Name,
                Description = !string.IsNullOrWhiteSpace(loc.Description) ? loc.Description : preset.Description
            };
        }
        return preset;
    }

    public static DnsProviderInfo LocalizeDns(DnsProviderInfo provider, string languageCode)
    {
        if (IsEnglish(languageCode) && EnglishBundle.Value.DnsProviders.TryGetValue(provider.Id, out var loc))
        {
            return provider with
            {
                Name = !string.IsNullOrWhiteSpace(loc.Name) ? loc.Name : provider.Name,
                Description = !string.IsNullOrWhiteSpace(loc.Description) ? loc.Description : provider.Description
            };
        }
        return provider;
    }

    public static WindowsFeatureInfo LocalizeFeature(WindowsFeatureInfo feature, string languageCode)
    {
        if (IsEnglish(languageCode) && EnglishBundle.Value.OptionalFeatures.TryGetValue(feature.FeatureName, out var loc))
        {
            return feature with
            {
                DisplayName = !string.IsNullOrWhiteSpace(loc.DisplayName) ? loc.DisplayName : feature.DisplayName,
                Description = !string.IsNullOrWhiteSpace(loc.Description) ? loc.Description : feature.Description
            };
        }
        return feature;
    }

    public static WingetAppInfo LocalizeWinget(WingetAppInfo app, string languageCode)
    {
        if (!IsEnglish(languageCode)) return app;

        var bundle = EnglishBundle.Value;
        var category = bundle.WingetCategories.TryGetValue(app.Category, out var c) && !string.IsNullOrWhiteSpace(c) ? c : app.Category;
        var desc = bundle.WingetDescriptions.TryGetValue(app.Id, out var d) && !string.IsNullOrWhiteSpace(d) ? d : app.Description;
        return app with { Category = category, Description = desc };
    }

    public static bool HasEnglishTweak(string id) => EnglishBundle.Value.Tweaks.TryGetValue(id, out var t)
        && !string.IsNullOrWhiteSpace(t.Title) && !string.IsNullOrWhiteSpace(t.Description) && !string.IsNullOrWhiteSpace(t.Subcategory);

    public static bool HasEnglishPreset(string id) => EnglishBundle.Value.Presets.TryGetValue(id, out var p)
        && !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(p.Description);

    public static bool HasEnglishDns(string id) => EnglishBundle.Value.DnsProviders.TryGetValue(id, out var d)
        && !string.IsNullOrWhiteSpace(d.Name) && !string.IsNullOrWhiteSpace(d.Description);

    public static bool HasEnglishFeature(string featureName) => EnglishBundle.Value.OptionalFeatures.TryGetValue(featureName, out var f)
        && !string.IsNullOrWhiteSpace(f.DisplayName) && !string.IsNullOrWhiteSpace(f.Description);

    public static bool HasEnglishWinget(string packageId, string ruCategory) =>
        EnglishBundle.Value.WingetCategories.TryGetValue(ruCategory, out var c) && !string.IsNullOrWhiteSpace(c)
        && EnglishBundle.Value.WingetDescriptions.TryGetValue(packageId, out var d) && !string.IsNullOrWhiteSpace(d);

    private static bool IsEnglish(string? lang) =>
        !string.IsNullOrWhiteSpace(lang)
        && lang.Trim().StartsWith("en", StringComparison.OrdinalIgnoreCase);
}
