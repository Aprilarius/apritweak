using System.Net;
using System.Net.Http;
using ApriTweaker.Catalog;
using ApriTweaker.Core.Services;
using ApriTweaker.Engine.Services;
using ApriTweaker.UI.ViewModels;

namespace ApriTweaker.Tests;

public sealed class StoreComplianceTests
{
    [Fact]
    public void BuildChannel_MatchesCompileConstant()
    {
#if STORE_BUILD
        Assert.True(AppBuildInfo.IsStoreBuild);
        Assert.Equal("Store", AppBuildInfo.ChannelName);
#else
        Assert.False(AppBuildInfo.IsStoreBuild);
        Assert.Equal("Standalone", AppBuildInfo.ChannelName);
#endif
    }

    [Fact]
    public void AchillesScriptResource_IsExcludedInStoreBuild()
    {
        var uiAssembly = typeof(MainViewModel).Assembly;
        var hasAchilles = uiAssembly.GetManifestResourceNames()
            .Any(n => n.EndsWith("AchillesScript.cmd", StringComparison.OrdinalIgnoreCase));

#if STORE_BUILD
        Assert.False(hasAchilles);
#else
        Assert.True(hasAchilles);
#endif
    }

    [Fact]
    public void CatalogAndPresets_RespectExcludeFromStoreFlag()
    {
        var builtIn = TweakCatalog.GetBuiltIn();
        var ids = builtIn.Select(t => t.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

#if STORE_BUILD
        Assert.DoesNotContain(builtIn, t => t.ExcludeFromStore);
        Assert.DoesNotContain("privacy-disable-save-zone-info", ids);
#else
        Assert.Contains("privacy-disable-save-zone-info", ids);
#endif

        foreach (var preset in TweakCatalog.GetPresets("en"))
        {
            foreach (var tweakId in preset.TweakIds)
            {
                Assert.True(ids.Contains(tweakId), $"Preset '{preset.Id}' references missing tweak '{tweakId}'.");
            }
        }
    }

    [Fact]
    public async Task TrustedInstaller_And_GitHubUpdateCheck_AreGuardedInStoreBuild()
    {
#if STORE_BUILD
        var ti = new WindowsTrustedInstallerRunner();
        Assert.False(ti.IsAvailable);
        var (exitCode, _, stderr) = await ti.RunCommandAsync("whoami");
        Assert.Equal(-1, exitCode);
        Assert.Contains("Store", stderr, StringComparison.OrdinalIgnoreCase);

        using var throwingHandler = new ThrowingHttpHandler();
        using var updater = new GitHubUpdateCheckService(throwingHandler);
        var info = await updater.CheckLatestReleaseAsync("4.0.1");
        Assert.False(info.IsUpdateAvailable);
        Assert.Equal(string.Empty, info.ReleaseUrl);
        Assert.Contains("Microsoft Store", info.ReleaseNotes, StringComparison.OrdinalIgnoreCase);
#else
        await Task.CompletedTask;
        Assert.False(AppBuildInfo.IsStoreBuild);
#endif
    }

    private sealed class ThrowingHttpHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Store build must never call GitHub update endpoint.");
    }
}
