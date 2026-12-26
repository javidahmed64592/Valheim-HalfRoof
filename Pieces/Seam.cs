using System.Collections.Generic;
using System.Linq;

using UnityEngine;

namespace HalfRoof.Pieces;

/// <summary>
/// The line where the two sides of a cut meet. Shingles and straw aren't exactly as thick everywhere, so the sides are
/// up to a few centimetres apart, which shows as a line that can be seen through. This moves them together. It also
/// evens out the shading: the game's planks can be shaded as if they were slightly bent, and the game's hard step
/// between light and dark would show the difference as an edge.
/// </summary>
internal sealed class Seam
{
    /// <summary>What is further apart than this, in metres, is a different shingle or layer of straw.</summary>
    private const float Reach = 0.05f;
    private const float SamePoint = 0.005f;
    private const float SameFace = 0.8f;

    private readonly Side _near = new();
    private readonly Side _far = new();

    /// <summary>Adds a vertex that lies on the seam, at the place where it ends up.</summary>
    public void Add(int index, Vector3 point, bool farSide)
    {
        (farSide ? _far : _near).Add(index, point);
    }

    /// <summary>
    /// Moves the two sides together. Corners that belong together meet halfway, and the others go to the nearest edge
    /// of the other side. Vertices in the same place stay together, so this doesn't open other gaps.
    /// </summary>
    /// <param name="points">Where all the mesh's vertices are. Those on the seam are changed.</param>
    /// <param name="triangles">The mesh's triangles, three indices each.</param>
    public void Close(List<Vector3> points, IEnumerable<IReadOnlyList<int>> triangles)
    {
        foreach (IReadOnlyList<int> list in triangles)
        {
            for (int i = 0; i + 2 < list.Count; i += 3)
            {
                Vector3 across = Vector3.Cross(points[list[i + 1]] - points[list[i]], points[list[i + 2]] - points[list[i]]);
                float size = Mathf.Sqrt(across.sqrMagnitude);
                if (size > 0f)
                {
                    _near.AddFace(list[i], list[i + 1], list[i + 2], across / size);
                    _far.AddFace(list[i], list[i + 1], list[i + 2], across / size);
                }
            }
        }

        MeetHalfway();
        _near.MoveOnto(_far);
        _far.MoveOnto(_near);
        _near.Write(points);
        _far.Write(points);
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

    /// <summary>Moves corners of both sides that are each other's nearest to the point between them.</summary>
    private void MeetHalfway()
    {
        List<(Spot Near, Spot Far)> pairs = [.. _near.Spots
            .Select(spot => (Near: spot, Far: spot.Nearest(_far.Spots)))
            .Where(pair => pair.Far != null && pair.Far.Nearest(_near.Spots) == pair.Near)];
        foreach ((Spot near, Spot far) in pairs)
        {
            Vector3 middle = (near.Point + far.Point) / 2f;
            near.MeetAt(middle);
            far.MeetAt(middle);
        }
    }

    private static void Match(Side side, Side otherSide, List<Vector3> normals, List<(int Index, Vector3 Normal)> joined)
    {
        foreach (Spot spot in side.Spots)
        {
            List<int> others = [.. otherSide.Spots
                .Where(other => (spot.Point - other.Point).sqrMagnitude < SamePoint * SamePoint)
                .SelectMany(other => other.Vertices)];
            foreach (int index in spot.Vertices)
            {
                float best = SameFace;
                Vector3 match = Vector3.zero;
                foreach (int other in others)
                {
                    float likeness = Vector3.Dot(normals[index], normals[other]);
                    if (likeness > best)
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

    /// <summary>A place on the seam, with all the vertices of one side that are there.</summary>
    private sealed class Spot(Vector3 point)
    {
        public Vector3 Point { get; private set; } = point;

        /// <summary>Whether it met a corner of the other side.</summary>
        public bool Met { get; private set; }

        public List<int> Vertices { get; } = [];

        /// <summary>The directions of the faces that end here.</summary>
        public List<Vector3> Faces { get; } = [];

        public void MeetAt(Vector3 point)
        {
            Point = point;
            Met = true;
        }

        public void MoveTo(Vector3 point)
        {
            Point = point;
        }

        /// <summary>The nearest spot within reach that has a face in the same direction, or null.</summary>
        public Spot Nearest(List<Spot> spots)
        {
            Spot nearest = null;
            float best = Reach * Reach;
            foreach (Spot spot in spots)
            {
                float distance = (spot.Point - Point).sqrMagnitude;
                if (distance < best && Faces.Exists(face => spot.Faces.Exists(other => Vector3.Dot(face, other) > SameFace)))
                {
                    best = distance;
                    nearest = spot;
                }
            }

            return nearest;
        }
    }

    /// <summary>One side of the cut: its vertices on the seam, and the edges between them.</summary>
    private sealed class Side
    {
        private const float Grid = 10000f;

        private readonly Dictionary<(int X, int Y, int Z), Spot> _places = [];
        private readonly Dictionary<int, Spot> _spotOf = [];
        private readonly List<(Spot From, Spot To, Vector3 Face)> _edges = [];

        public List<Spot> Spots { get; } = [];

        public void Add(int index, Vector3 point)
        {
            (int X, int Y, int Z) place = (Mathf.RoundToInt(point.x * Grid), Mathf.RoundToInt(point.y * Grid), Mathf.RoundToInt(point.z * Grid));
            if (!_places.TryGetValue(place, out Spot spot))
            {
                spot = new Spot(point);
                _places[place] = spot;
                Spots.Add(spot);
            }

            spot.Vertices.Add(index);
            _spotOf[index] = spot;
        }

        /// <summary>Remembers the edge that a triangle has on the seam, if it has one on this side.</summary>
        public void AddFace(int a, int b, int c, Vector3 face)
        {
            AddEdge(a, b, face);
            AddEdge(b, c, face);
            AddEdge(c, a, face);
        }

        /// <summary>Moves the spots that met no corner to the nearest edge of the other side, if one is within reach.</summary>
        public void MoveOnto(Side other)
        {
            List<(Spot Spot, Vector3 Target)> moves = [];
            foreach (Spot spot in Spots.Where(spot => !spot.Met))
            {
                float best = Reach * Reach;
                Vector3 target = spot.Point;
                foreach ((Spot from, Spot to, Vector3 face) in other._edges)
                {
                    if (!spot.Faces.Exists(own => Vector3.Dot(own, face) > SameFace))
                    {
                        continue;
                    }

                    Vector3 edge = to.Point - from.Point;
                    float share = Mathf.Clamp01(Vector3.Dot(spot.Point - from.Point, edge) / Mathf.Max(edge.sqrMagnitude, 1e-12f));
                    Vector3 point = from.Point + (edge * share);
                    float distance = (point - spot.Point).sqrMagnitude;
                    if (distance < best)
                    {
                        best = distance;
                        target = point;
                    }
                }

                moves.Add((spot, target));
            }

            foreach ((Spot spot, Vector3 target) in moves)
            {
                spot.MoveTo(target);
            }
        }

        public void Write(List<Vector3> points)
        {
            foreach (Spot spot in Spots)
            {
                foreach (int index in spot.Vertices)
                {
                    points[index] = spot.Point;
                }
            }
        }

        private void AddEdge(int from, int to, Vector3 face)
        {
            if (_spotOf.TryGetValue(from, out Spot first) && _spotOf.TryGetValue(to, out Spot second) && first != second)
            {
                _edges.Add((first, second, face));
                first.Faces.Add(face);
                second.Faces.Add(face);
            }
        }
    }
}
