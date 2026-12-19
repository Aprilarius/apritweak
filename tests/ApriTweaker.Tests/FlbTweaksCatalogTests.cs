using ApriTweaker.Catalog;
using ApriTweaker.Core.Services;
using Xunit;

namespace ApriTweaker.Tests;

public sealed class FlbTweaksCatalogTests
{
    [Fact]
    public void FlbCatalog_HasAllSixSubsections_UniqueIds_AndValidOperations()
    {
        var all = FlbTweaksCatalog.GetAll();
        Assert.True(all.Count >= 34);

        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in all)
        {
            Assert.True(ids.Add(entry.Definition.Id), $"Duplicate FLB tweak ID: {entry.Definition.Id}");
            Assert.False(string.IsNullOrWhiteSpace(entry.Definition.Title));
            Assert.False(string.IsNullOrWhiteSpace(entry.Definition.Description));
            Assert.False(string.IsNullOrWhiteSpace(entry.SourceFile));
            Assert.NotEmpty(entry.Definition.Operations);
        }

        foreach (FlbSubsection sub in Enum.GetValues<FlbSubsection>())
        {
            Assert.Contains(all, e => e.Subsection == sub);
        }
    }

    [Fact]
    public void FlbCatalog_RespectsStoreBuildExclusion()
    {
        var all = FlbTweaksCatalog.GetAll();
        if (AppBuildInfo.IsStoreBuild)
        {
            Assert.DoesNotContain(all, e => e.Definition.ExcludeFromStore);
            Assert.DoesNotContain(all, e => e.Definition.Id is "flb-sec-uac-off" or "flb-sec-firewall-off" or "flb-perf-meltdown-off");
        }
        else
        {
            Assert.Equal(37, all.Count);
        }
    }
}
