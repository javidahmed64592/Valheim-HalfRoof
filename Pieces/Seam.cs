using System.Collections.Generic;

using UnityEngine;

namespace HalfRoof.Pieces;

/// <summary>
/// The line where the two sides of a cut meet. The game's planks can be shaded as if they were slightly bent, so the
/// normals on both sides differ, and the game's hard step between light and dark would show that as an edge.
/// </summary>
internal sealed class Seam
{
    private const float SamePoint = 0.005f;
    private const float SameFace = 0.8f;

    private readonly List<(int Index, Vector3 Point)> _near = [];
    private readonly List<(int Index, Vector3 Point)> _far = [];

    /// <summary>Adds a vertex that lies on the seam, at the place where it ends up.</summary>
    public void Add(int index, Vector3 point, bool farSide)
    {
        (farSide ? _far : _near).Add((index, point));
    }

    /// <summary>Gives vertices that meet, and belong to the same face, the normal in between.</summary>
    public void Join(List<Vector3> normals)
    {
        List<(int Index, Vector3 Normal)> joined = [];
        Match(_near, _far, normals, joined);
        Match(_far, _near, normals, joined);
        foreach ((int index, Vector3 normal) in joined)
        {
            normals[index] = normal;
        }
    }

    private static void Match(
        List<(int Index, Vector3 Point)> side,
        List<(int Index, Vector3 Point)> otherSide,
        List<Vector3> normals,
        List<(int Index, Vector3 Normal)> joined)
    {
        foreach ((int index, Vector3 point) in side)
        {
            float best = SameFace;
            Vector3 match = Vector3.zero;
            foreach ((int other, Vector3 otherPoint) in otherSide)
            {
                float likeness = Vector3.Dot(normals[index], normals[other]);
                if (likeness > best && (point - otherPoint).sqrMagnitude < SamePoint * SamePoint)
                {
                    best = likeness;
                    match = normals[other];
                }
            }

            if (match != Vector3.zero)
            {
                joined.Add((index, (normals[index] + match).normalized));
            }
        }
    }
}
