using System.Collections.Generic;

namespace HalfRoof.Pieces;

/// <summary>
/// Every piece the mod adds, in the order the hammer has the game's roofs, and the only file to change to add one.
/// The cuts were found and looked at with Valheim-ModKit; docs/design.md says how they were chosen.
/// </summary>
internal static class RoofRegistry
{
    /// <summary>Half of a 2 m wide roof, out of the middle: two of the four planks.</summary>
    private static readonly RoofCut Middle = new(-0.5f, 1f);

    /// <summary>One of the three shingles across a shingle roof, which leaves two whole ones.</summary>
    private static readonly RoofCut OneShingle = new(-0.335f, 2f / 3f);

    /// <summary>Two of the five tiles across a grausten roof, which leaves three whole ones.</summary>
    private static readonly RoofCut TwoTiles = new(-0.4f, 0.8f);

    /// <summary>All pieces, in the hammer's order.</summary>
    public static readonly IReadOnlyList<RoofDefinition> All =
    [
        // Thatch
        .. Slope("wood_roof", Middle, new RoofCut(-0.65f, 1.118f)),
        .. Slope("wood_roof_45", Middle, new RoofCut(-0.924f, 1.4142f)),
        .. Slope("wood_roof_67", Middle, new RoofCut(-1.771f, 2.2361f)),
        Corner("wood_roof_icorner"),
        Corner("wood_roof_icorner_45"),
        Corner("wood_roof_icorner_67"),
        Corner("wood_roof_ocorner"),
        Corner("wood_roof_ocorner_45"),
        Corner("wood_roof_ocorner_67"),
        Ridge("wood_roof_top", Middle),
        Ridge("wood_roof_top_45", Middle),
        Ridge("wood_roof_top_67", Middle),

        // Shingles
        // Three rows of shingles, each half a shingle to the side of the last: whichever is taken out, the rest don't fit.
        .. Slope("darkwood_roof", OneShingle, RoofCut.Nothing),
        .. Slope("darkwood_roof_45", OneShingle, new RoofCut(-0.724f, 1.4142f)),
        // Three rows of shingles: one is taken out, which leaves two whole ones.
        .. Slope("darkwood_roof_67", OneShingle, new RoofCut(-0.221f, 1.4907f)),
        Corner("darkwood_roof_icorner"),
        Corner("darkwood_roof_icorner_45"),
        Corner("darkwood_roof_icorner_67"),
        Corner("darkwood_roof_ocorner"),
        Corner("darkwood_roof_ocorner_45"),
        Corner("darkwood_roof_ocorner_67"),
        Ridge("darkwood_roof_top", OneShingle),
        Ridge("darkwood_roof_top_45", OneShingle),
        Ridge("darkwood_roof_top_67", OneShingle),

        // Grausten
        .. Slope("piece_grausten_roof_45", TwoTiles, new RoofCut(-0.35f, 1.4142f)),
        Corner("piece_grausten_roof_45_corner"),
        Corner("piece_grausten_roof_45_corner2"),
        .. Slope("piece_grausten_roof_45_arch", TwoTiles, new RoofCut(-0.449f, 1.4142f)),
        Corner("piece_grausten_roof_45_arch_corner"),
        Corner("piece_grausten_roof_45_arch_corner2"),
    ];

    private static RoofDefinition[] Slope(string source, RoofCut width, RoofCut slope)
    {
        return
        [
            new RoofDefinition(source, RoofSize.HalfWidth, width: width),
            new RoofDefinition(source, RoofSize.HalfHeight, slope: slope),
            new RoofDefinition(source, RoofSize.Quarter, width, slope),
        ];
    }

    private static RoofDefinition Ridge(string source, RoofCut width)
    {
        return new RoofDefinition(source, RoofSize.HalfRidge, width: width);
    }

    private static RoofDefinition Corner(string source)
    {
        return new RoofDefinition(source, RoofSize.QuarterCorner);
    }
}
