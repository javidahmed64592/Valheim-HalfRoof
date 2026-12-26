using System;

namespace HalfRoof.Pieces;

/// <summary>One new piece: a smaller version of one of the game's roofs.</summary>
/// <param name="source">The prefab name of the game's roof.</param>
/// <param name="size">How much smaller it gets.</param>
/// <param name="width">What to cut out across the width, when that is halved.</param>
/// <param name="slope">What to cut out down the slope, when that is halved.</param>
internal sealed class RoofDefinition(string source, RoofSize size, RoofCut width = null, RoofCut slope = null)
{
    private const string PiecePrefix = "piece_";

    /// <summary>The prefab name of the game's roof.</summary>
    public string Source { get; } = source;

    /// <summary>How the piece's size compares with the game's.</summary>
    public RoofSize Size { get; } = size;

    /// <summary>What to cut out across the width, or null to keep the width.</summary>
    public RoofCut Width { get; } = width;

    /// <summary>What to cut out down the slope, or null to keep the height.</summary>
    public RoofCut Slope { get; } = slope;

    /// <summary>
    /// The new piece's prefab name. Worlds are saved with it, so it can never change. It keeps the word "roof", which
    /// No Slip On Roof looks for.
    /// </summary>
    public string Name { get; } = Prefix(size) + (source.StartsWith(PiecePrefix, StringComparison.Ordinal)
        ? source.Substring(PiecePrefix.Length)
        : source);

    /// <summary>The token for the size, which goes after the game's own name for the roof.</summary>
    public string SizeToken { get; } = size switch
    {
        RoofSize.HalfWidth => "$halfroof_half_width",
        RoofSize.HalfHeight => "$halfroof_half_height",
        RoofSize.HalfRidge => "$halfroof_half",
        RoofSize.Quarter or RoofSize.QuarterCorner => "$halfroof_quarter",
        _ => throw new ArgumentOutOfRangeException(nameof(size)),
    };

    /// <summary>Which part of the game's price the piece costs, going by the area it covers.</summary>
    public float CostRatio { get; } = size is RoofSize.Quarter or RoofSize.QuarterCorner ? 0.25f : 0.5f;

    /// <summary>How much of an ingredient the piece costs: its share, rounded up.</summary>
    public int Cost(int sourceAmount)
    {
        return Math.Max(1, (int)Math.Ceiling(sourceAmount * CostRatio));
    }

    private static string Prefix(RoofSize size)
    {
        return size switch
        {
            RoofSize.HalfWidth => "half_width_",
            RoofSize.HalfHeight => "half_height_",
            RoofSize.HalfRidge => "half_",
            RoofSize.Quarter or RoofSize.QuarterCorner => "quarter_",
            _ => throw new ArgumentOutOfRangeException(nameof(size)),
        };
    }
}
