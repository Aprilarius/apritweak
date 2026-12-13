using System.Net;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Enums;
using ApriTweaker.Core.Models;
using ApriTweaker.Engine.Services;

namespace ApriTweaker.Tests;

public sealed class CatalogIntegrityTests
{
    [Fact]
    public void Catalog_AllTweaksHaveUniqueIdsAndOperations()
    {
        var tweaks = TweakCatalog.GetAll();
        var minExpected = ApriTweaker.Core.Services.AppBuildInfo.IsStoreBuild ? 257 : 260;
        Assert.True(tweaks.Count >= minExpected, $"Expected {minExpected}+ tweaks in catalog, got {tweaks.Count}");

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var registryTargets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tweak in tweaks)
        {
            Assert.False(string.IsNullOrWhiteSpace(tweak.Id));
            Assert.True(ids.Add(tweak.Id), $"Duplicate tweak ID detected: {tweak.Id}");
            Assert.False(string.IsNullOrWhiteSpace(tweak.Title));
            Assert.False(string.IsNullOrWhiteSpace(tweak.Description));
            Assert.NotEmpty(tweak.Operations);
            Assert.True(!tweak.MaxWindowsBuild.HasValue || tweak.MinWindowsBuild <= tweak.MaxWindowsBuild.Value,
                $"Tweak '{tweak.Id}' has invalid build range.");

            var needsAdminOp = tweak.Operations.Any(op => op switch
            {
                RegistryOperation r => r.Hive == RegistryHiveKind.LocalMachine,
                ServiceOperation => true,
                ScheduledTaskOperation => true,
                _ => false
            });
            if (needsAdminOp)
            {
                Assert.True(tweak.RequiresAdmin, $"Tweak '{tweak.Id}' modifies HKLM/Service/Task without RequiresAdmin = true.");
            }

            foreach (var op in tweak.Operations)
            {
                switch (op)
                {
                    case RegistryOperation reg:
                        Assert.False(string.IsNullOrWhiteSpace(reg.SubKey), $"Empty SubKey in '{tweak.Id}'");
                        Assert.False(reg.SubKey.StartsWith('\\') || reg.SubKey.EndsWith('\\'),
                            $"Leading/trailing backslash in SubKey '{reg.SubKey}' for '{tweak.Id}'");
                        Assert.False(reg.SubKey.StartsWith("HKLM", StringComparison.OrdinalIgnoreCase)
                            || reg.SubKey.StartsWith("HKCU", StringComparison.OrdinalIgnoreCase)
                            || reg.SubKey.StartsWith("HKEY_", StringComparison.OrdinalIgnoreCase),
                            $"Hive prefix in SubKey '{reg.SubKey}' for '{tweak.Id}'");
                        Assert.NotNull(reg.AppliedValue);
                        if (reg.DefaultValue is not null && reg.ValueType is RegistryDataType.DWord or RegistryDataType.QWord)
                        {
                            Assert.NotEqual(
                                Convert.ToInt64(reg.AppliedValue, System.Globalization.CultureInfo.InvariantCulture),
                                Convert.ToInt64(reg.DefaultValue, System.Globalization.CultureInfo.InvariantCulture));
                        }
                        var regKey = $"{reg.Hive}|{reg.View}|{reg.SubKey}|{reg.ValueName}";
                        if (registryTargets.TryGetValue(regKey, out var existingTweakId))
                        {
                            // Mutually-exclusive value options (e.g. TaskbarGlomLevel = 1 vs 2) are allowed only as documented radio choices.
                            var isExpectedMultiChoice = reg.ValueName.Equals("TaskbarGlomLevel", StringComparison.OrdinalIgnoreCase);
                            Assert.True(isExpectedMultiChoice,
                                $"Registry target '{regKey}' is modified by both '{existingTweakId}' and '{tweak.Id}'.");
                        }
                        registryTargets[regKey] = tweak.Id;
                        break;
                    case ServiceOperation svc:
                        Assert.False(string.IsNullOrWhiteSpace(svc.ServiceName));
                        break;
                    case ScheduledTaskOperation task:
                        Assert.False(string.IsNullOrWhiteSpace(task.TaskPath));
                        Assert.False(string.IsNullOrWhiteSpace(task.TaskName));
                        break;
                    case CommandOperation cmd:
                        Assert.False(string.IsNullOrWhiteSpace(cmd.ApplyCommand));
                        Assert.True(string.IsNullOrWhiteSpace(cmd.DetectCommand) || cmd.ExpectedAppliedOutput is not null,
                            $"CommandOperation in '{tweak.Id}' has DetectCommand without ExpectedAppliedOutput.");
                        break;
                }
            }
        }
    }

    [Fact]
    public void Presets_ReferenceOnlyValidTweakIds()
    {
        var validIds = TweakCatalog.GetAll().Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var presets = TweakCatalog.GetPresets();

        Assert.NotEmpty(presets);
        foreach (var preset in presets)
        {
            Assert.NotEmpty(preset.TweakIds);
            foreach (var id in preset.TweakIds)
            {
                Assert.True(validIds.Contains(id), $"Preset '{preset.Id}' references unknown tweak '{id}'.");
            }
        }
    }

    [Fact]
    public void ToolboxCatalog_HasValidDnsFeaturesAndWingetApps()
    {
        var dns = ToolboxCatalog.GetDnsProviders();
        var features = ToolboxCatalog.GetOptionalFeatures();
        var winget = ToolboxCatalog.GetEssentialWingetApps();

        Assert.NotEmpty(dns);
        Assert.NotEmpty(features);
        Assert.NotEmpty(winget);

        Assert.Equal(dns.Count, dns.Select(d => d.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var provider in dns)
        {
            Assert.False(string.IsNullOrWhiteSpace(provider.Name));
            Assert.True(IPAddress.TryParse(provider.PrimaryIpv4, out _), $"Invalid PrimaryIpv4 for '{provider.Id}': {provider.PrimaryIpv4}");
            Assert.True(string.IsNullOrWhiteSpace(provider.SecondaryIpv4) || IPAddress.TryParse(provider.SecondaryIpv4, out _));
        }

        Assert.Equal(features.Count, features.Select(f => f.FeatureName).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(features, f => Assert.False(string.IsNullOrWhiteSpace(f.DisplayName)));

        Assert.Equal(winget.Count, winget.Select(w => w.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(winget, w => Assert.True(ToolboxServices.IsValidWingetId(w.Id), $"Invalid Winget ID '{w.Id}'"));

        var appraiser = Assert.Single(TweakCatalog.GetAll(), t => t.Id == "task-disable-appraiser");
        var cmdOp = Assert.IsType<CommandOperation>(Assert.Single(appraiser.Operations));
        Assert.Contains("@('Microsoft Compatibility Appraiser', 'Microsoft Compatibility Appraiser Exp') | ForEach-Object", cmdOp.DetectCommand);
    }

    [Fact]
    public void ShellTaskbarAndContextMenuTweaks_DeclareExplorerRestartFlag()
    {
        var tweaks = TweakCatalog.GetAll();
        var shellTargets = tweaks.Where(t =>
            t.Id.StartsWith("ui-taskbar-", StringComparison.OrdinalIgnoreCase)
            || t.Id.StartsWith("ui-context-", StringComparison.OrdinalIgnoreCase)
            || t.Id.StartsWith("ui-explorer-", StringComparison.OrdinalIgnoreCase)
            || t.Id.StartsWith("ui-start-", StringComparison.OrdinalIgnoreCase)
            || t.Id is "debloat-disable-chat-taskbar" or "debloat-disable-phone-link-start" or "privacy-disable-explorer-search-history");

        foreach (var tweak in shellTargets)
        {
            Assert.True(tweak.RequiresExplorerRestart,
                $"Shell/Taskbar/Context tweak '{tweak.Id}' must declare RequiresExplorerRestart so Explorer restarts automatically.");
        }
    }

    [Fact]
    public void CatalogLocalization_CoversAllTweaksPresetsDnsFeaturesAndWingetAppsInEnglish()
    {
        foreach (var tweak in TweakCatalog.GetAll())
        {
            Assert.True(CatalogLocalization.HasEnglishTweak(tweak.Id),
                $"Missing English localization for tweak '{tweak.Id}'.");
            var en = CatalogLocalization.GetTweakText(tweak, "en");
            Assert.NotEqual(tweak.Title, en.Title);
        }

        foreach (var preset in TweakCatalog.GetPresets("ru"))
        {
            Assert.True(CatalogLocalization.HasEnglishPreset(preset.Id),
                $"Missing English localization for preset '{preset.Id}'.");
        }

        foreach (var dns in ToolboxCatalog.GetDnsProviders("ru"))
        {
            Assert.True(CatalogLocalization.HasEnglishDns(dns.Id),
                $"Missing English localization for DNS provider '{dns.Id}'.");
        }

        foreach (var feat in ToolboxCatalog.GetOptionalFeatures("ru"))
        {
            Assert.True(CatalogLocalization.HasEnglishFeature(feat.FeatureName),
                $"Missing English localization for feature '{feat.FeatureName}'.");
        }

        var wingetApps = ToolboxCatalog.GetEssentialWingetApps("ru");
        Assert.True(wingetApps.Count >= 90, $"Expected 90+ curated Winget apps, got {wingetApps.Count}");
        var wingetIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var app in wingetApps)
        {
            Assert.True(wingetIds.Add(app.Id), $"Duplicate Winget ID detected: {app.Id}");
            Assert.True(CatalogLocalization.HasEnglishWinget(app.Id, app.Category),
                $"Missing English localization for winget app '{app.Id}' / category '{app.Category}'.");
        }
    }
}
