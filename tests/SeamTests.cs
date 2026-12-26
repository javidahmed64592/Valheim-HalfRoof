using System.Collections.Generic;

using HalfRoof.Pieces;

using UnityEngine;

using Xunit;

namespace HalfRoof.Tests;

public class SeamTests
{
    private static readonly Vector3 Up = Vector3.up;
    private static readonly Vector3 Tilted = new Vector3(0.3f, 1f, 0f).normalized;

    [Fact]
    public void VerticesThatMeetGetTheNormalInBetween()
    {
        List<Vector3> normals = Join([Up, Tilted], Vector3.zero);

        Assert.Equal(normals[0], normals[1]);
        Assert.InRange(Vector3.Distance((Up + Tilted).normalized, normals[0]), 0f, 1e-5f);
    }

    [Fact]
    public void VerticesOfDifferentFacesKeepTheirs()
    {
        Assert.Equal([Up, Vector3.right], Join([Up, Vector3.right], Vector3.zero));
    }

    [Fact]
    public void VerticesThatDoNotMeetKeepTheirs()
    {
        Assert.Equal([Up, Tilted], Join([Up, Tilted], new Vector3(0f, 0f, 0.1f)));
    }

    [Fact]
    public void SidesThatAreCloseMeetHalfway()
    {
        List<Vector3> points = Close(gap: 0.02f);

        Assert.Equal(points[0], points[3]);
        Assert.Equal(points[1], points[4]);
        Assert.Equal(0.01f, points[0].y, 5);
    }

    [Fact]
    public void SidesThatAreFarApartStay()
    {
        List<Vector3> points = Close(gap: 0.2f);

        Assert.Equal(0f, points[0].y);
        Assert.Equal(0.2f, points[3].y);
    }

    [Fact]
    public void CornersWithoutAPartnerGoToTheEdge()
    {
        // The far side's edge ends 0.3 m before the near side's, so the far corner at x = 0.7 has no partner.
        List<Vector3> points = Close(gap: 0.02f, farEnd: 0.7f);

        Assert.Equal(points[0], points[3]);
        // The near side's edge now goes from half the gap to nothing, and the corner lies on it.
        Assert.Equal(0.01f * 0.3f, points[4].y, 3);
    }

    [Fact]
    public void VerticesInTheSamePlaceStayTogether()
    {
        List<Vector3> points = Close(gap: 0.02f);

        Assert.Equal(points[0], points[6]);
    }

    /// <summary>
    /// Closes the seam between two flat triangles, each with an edge along X, the far one a little higher. A third
    /// triangle of another face, on the near side, shares the first corner.
    /// </summary>
    private static List<Vector3> Close(float gap, float farEnd = 1f)
    {
        List<Vector3> points =
        [
            new(0f, 0f, 0f), new(1f, 0f, 0f), new(0f, 0f, -1f),
            new(0f, gap, 0f), new(farEnd, gap, 0f), new(0f, gap, 1f),
            new(0f, 0f, 0f), new(0f, -1f, 0f), new(0f, 0f, -1f),
        ];
        Seam seam = new();
        seam.Add(0, points[0], farSide: false);
        seam.Add(1, points[1], farSide: false);
        seam.Add(3, points[3], farSide: true);
        seam.Add(4, points[4], farSide: true);
        seam.Add(6, points[6], farSide: false);
        seam.Close(points, [[0, 1, 2], [4, 3, 5], [6, 7, 8]]);
        return points;
    }

    private static List<Vector3> Join(List<Vector3> normals, Vector3 farPoint)
    {
        Seam seam = new();
        seam.Add(0, Vector3.zero, farSide: false);
        seam.Add(1, farPoint, farSide: true);
        seam.Join(normals);
        return normals;
    }
}
