using System.Linq;

using HalfRoof.Pieces;

using UnityEngine;

using Xunit;

namespace HalfRoof.Tests;

public class SlopeFrameTests
{
    private static readonly RoofCut Any = new(0f, 1f);

    /// <summary>The snap points of the game's 67° roof, whose middle isn't at its root.</summary>
    private static readonly Vector3[] Steep = [new(1f, 3f, -1f), new(1f, -1f, 1f), new(-1f, 3f, -1f), new(-1f, -1f, 1f)];

    private static readonly Vector3[] Ridge =
        [new(1f, 0f, -1f), new(1f, 0f, 1f), new(-1f, 0f, -1f), new(-1f, 0f, 1f), new(1f, 1f, 0f), new(-1f, 1f, 0f)];

    [Fact]
    public void HalfWidthOnlyMovesPointsAcrossTheWidth()
    {
        AssertMapped(Steep, new RoofDefinition("a_roof", RoofSize.HalfWidth, width: Any), new Vector3(0.5f, 1f, 1f));
    }

    [Fact]
    public void HalfHeightKeepsTheAngle()
    {
        AssertMapped(Steep, new RoofDefinition("a_roof", RoofSize.HalfHeight, slope: Any), new Vector3(1f, 0.5f, 0.5f));
    }

    [Fact]
    public void QuarterIsHalfInEveryDirection()
    {
        AssertMapped(Steep, new RoofDefinition("a_roof", RoofSize.Quarter, Any, Any), new Vector3(0.5f, 0.5f, 0.5f));
    }

    [Fact]
    public void RidgeKeepsItsHeight()
    {
        AssertMapped(Ridge, new RoofDefinition("a_roof", RoofSize.HalfRidge, width: Any), new Vector3(0.5f, 1f, 1f));
    }

    [Fact]
    public void ThicknessStays()
    {
        SlopeFrame frame = SlopeFrame.From(Steep, new RoofDefinition("a_roof", RoofSize.Quarter, Any, Any));
        Vector3 outwards = Vector3.Cross(frame.Down, Vector3.right);

        Assert.Equal(0.2f, Vector3.Distance(frame.Map(frame.Center), frame.Map(frame.Center + (outwards * 0.2f))), 4);
    }

    private static void AssertMapped(Vector3[] snaps, RoofDefinition definition, Vector3 scale)
    {
        SlopeFrame frame = SlopeFrame.From(snaps, definition);
        Assert.All(snaps, snap => Assert.InRange(Vector3.Distance(Vector3.Scale(snap, scale), frame.Map(snap)), 0f, 1e-5f));
        Assert.Equal(snaps.Length, snaps.Select(frame.Map).Distinct().Count());
    }
}
