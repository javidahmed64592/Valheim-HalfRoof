namespace HalfRoof.Pieces;

/// <summary>How a new piece's size compares with the game's piece.</summary>
internal enum RoofSize
{
    /// <summary>A slope with half the width.</summary>
    HalfWidth = 0,

    /// <summary>A slope with half the height at the same angle, so it also reaches half as far.</summary>
    HalfHeight = 1,

    /// <summary>A slope with half the width and half the height.</summary>
    Quarter = 2,

    /// <summary>A ridge with half the length.</summary>
    HalfRidge = 3,

    /// <summary>A corner with half the size in every direction, which covers a quarter of the area.</summary>
    QuarterCorner = 4,
}
