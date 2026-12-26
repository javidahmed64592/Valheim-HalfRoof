namespace HalfRoof.Pieces;

/// <summary>
/// A slab to cut out of a roof to halve it in one direction, so shingles and tiles keep their size. When the slab is
/// shorter than half, to take out whole shingles, the rest is squashed to fit. Positions are in metres from the
/// middle of the piece, across its width or down its slope, and come from Valheim-ModKit (see docs/design.md).
/// </summary>
/// <param name="start">Where the slab starts.</param>
/// <param name="length">How much is taken out.</param>
internal sealed class RoofCut(float start, float length)
{
    /// <summary>Takes nothing out, so the whole roof is squashed to half.</summary>
    public static readonly RoofCut Nothing = new(0f, 0f);

    /// <summary>Where the slab starts.</summary>
    public float Start { get; } = start;

    /// <summary>How much is taken out.</summary>
    public float Length { get; } = length;

    /// <summary>Where the slab ends.</summary>
    public float End => Start + Length;

    /// <summary>How much the rest is squashed for a piece this long to end up half as long. 1 means not at all.</summary>
    public float SquashFor(float pieceLength)
    {
        return pieceLength / 2f / (pieceLength - Length);
    }
}
