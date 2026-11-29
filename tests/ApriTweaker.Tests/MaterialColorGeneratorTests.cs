using System.Windows.Media;
using ApriTweaker.UI.Theme;

namespace ApriTweaker.Tests;

public sealed class MaterialColorGeneratorTests
{
    [Fact]
    public void Generate_DarkAndLightPalettes_MaintainContrastAndDistinctSurfaces()
    {
        var seed = Color.FromRgb(0x67, 0x50, 0xA4);
        var dark = MaterialDesign3ColorGenerator.Generate(seed, isDark: true);
        var light = MaterialDesign3ColorGenerator.Generate(seed, isDark: false);

        Assert.True(dark.IsDark);
        Assert.False(light.IsDark);

        // Dark mode surfaces ascend in luminance from Lowest to Highest
        Assert.True(Luminance(dark.SurfaceContainerLowest) < Luminance(dark.SurfaceContainerHighest));
        Assert.True(Luminance(dark.OnSurface) > Luminance(dark.Surface));

        // Light mode surfaces descend slightly in luminance from Lowest to Highest
        Assert.True(Luminance(light.SurfaceContainerLowest) > Luminance(light.SurfaceContainerHighest));
        Assert.True(Luminance(light.OnSurface) < Luminance(light.Surface));
    }

    private static double Luminance(Color c) =>
        (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255.0;
}
