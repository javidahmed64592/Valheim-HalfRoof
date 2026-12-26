using HalfRoof.Pieces;

using UnityEngine;

using Xunit;

namespace HalfRoof.Tests;

public class RoofIconTests
{
    private static readonly Color32 Clear = new(0, 0, 0, 0);
    private static readonly Color32 Straw = new(100, 80, 40, 255);

    [Fact]
    public void SeeThroughPixelsDoNotDarkenTheEdge()
    {
        Color32 pixel = Assert.Single(RoofIcon.Shrink([Straw, Clear, Clear, Straw], size: 1, factor: 2, brightness: 1f));

        Assert.Equal((100, 80, 40, 128), (pixel.r, pixel.g, pixel.b, pixel.a));
    }

    [Fact]
    public void BrightnessStopsAtWhite()
    {
        Color32 pixel = Assert.Single(RoofIcon.Shrink([Straw], size: 1, factor: 1, brightness: 3f));

        Assert.Equal((255, 240, 120, 255), (pixel.r, pixel.g, pixel.b, pixel.a));
    }

    [Fact]
    public void PixelsKeepTheirPlace()
    {
        Color32[] icon = RoofIcon.Shrink(
            [
                Straw, Straw, Clear, Clear,
                Straw, Straw, Clear, Clear,
                Clear, Clear, Clear, Clear,
                Clear, Clear, Clear, Clear,
            ],
            size: 2,
            factor: 2,
            brightness: 1f);

        Assert.Equal([255, 0, 0, 0], System.Array.ConvertAll(icon, pixel => (int)pixel.a));
    }
}
