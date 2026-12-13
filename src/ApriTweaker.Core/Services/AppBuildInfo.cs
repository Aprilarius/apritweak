namespace ApriTweaker.Core.Services;

/// <summary>
/// Compile-time and runtime distribution channel metadata (Standalone vs Microsoft Store MSIX).
/// </summary>
public static class AppBuildInfo
{
#if STORE_BUILD
    public static bool IsStoreBuild => true;
    public static string ChannelName => "Store";
#else
    public static bool IsStoreBuild => false;
    public static string ChannelName => "Standalone";
#endif

    /// <summary>
    /// Returns true when running inside a read-only MSIX/WindowsApps package container.
    /// </summary>
    public static bool IsPackagedApp
    {
        get
        {
            var baseDir = AppContext.BaseDirectory;
            return !string.IsNullOrWhiteSpace(baseDir)
                && baseDir.Contains(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase);
        }
    }
}
