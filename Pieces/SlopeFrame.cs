using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace HalfRoof.Pieces;

/// <summary>
/// Where a slope or ridge is, going by its snap points, and where each point goes when it's halved. Points across the
/// slope (its thickness) keep their distance. The middle moves towards the root by as much as the piece gets smaller,
/// so snap points stay on the 0.5 m grid the game's roofs are on.
/// </summary>
internal readonly struct SlopeFrame
{
    private readonly float _widthScale;
    private readonly float _slopeScale;

    private SlopeFrame(Vector3 center, Vector3 down, float width, float length, float widthScale, float slopeScale)
    {
        Center = center;
        Down = down;
        Width = width;
        Length = length;
        _widthScale = widthScale;
        _slopeScale = slopeScale;
    }

    /// <summary>The middle of the game's piece.</summary>
    public Vector3 Center { get; }

    /// <summary>The direction down the slope. For a ridge, which isn't cut that way, it's forward.</summary>
    public Vector3 Down { get; }

    /// <summary>The width of the game's piece, along the root's X axis.</summary>
    public float Width { get; }

    /// <summary>The length of the game's piece down the slope.</summary>
    public float Length { get; }

    /// <summary>The middle of the new piece.</summary>
    public Vector3 NewCenter => new(Center.x * _widthScale, Center.y * _slopeScale, Center.z * _slopeScale);

    /// <summary>How the new piece is scaled in the space of <see cref="Rotation"/>.</summary>
    public Vector3 Scale => new(_widthScale, 1f, _slopeScale);

    /// <summary>Turns X to the width and Z down the slope.</summary>
    public Quaternion Rotation => Quaternion.LookRotation(Down, Vector3.Cross(Down, Vector3.right));

    /// <summary>Finds a roof's frame from where its snap points are.</summary>
    public static SlopeFrame From(IReadOnlyCollection<Vector3> snaps, RoofDefinition definition)
    {
        Vector3 low = snaps.Aggregate(Vector3.Min);
        Vector3 high = snaps.Aggregate(Vector3.Max);
        Vector3 center = (low + high) / 2f;
        Vector3 slope = Vector3.forward * (high.z - low.z);
        if (definition.Size != RoofSize.HalfRidge)
        {
            slope = Average(snaps.Where(snap => snap.y < center.y)) - Average(snaps.Where(snap => snap.y > center.y));
        }

        return new SlopeFrame(
            center,
            slope.normalized,
            high.x - low.x,
            slope.magnitude,
            definition.Width != null ? 0.5f : 1f,
            definition.Slope != null ? 0.5f : 1f);
    }

    /// <summary>Where a point of the game's piece is on the new one.</summary>
    public Vector3 Map(Vector3 point)
    {
        Vector3 offset = point - Center;
        offset.x *= _widthScale;
        offset -= (1f - _slopeScale) * Vector3.Dot(offset, Down) * Down;
        return NewCenter + offset;
    }

    private static Vector3 Average(IEnumerable<Vector3> points)
    {
        Vector3[] all = [.. points];
        return all.Aggregate(Vector3.zero, (sum, point) => sum + point) / all.Length;
    }
}
