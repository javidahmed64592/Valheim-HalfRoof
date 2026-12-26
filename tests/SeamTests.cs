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

    private static List<Vector3> Join(List<Vector3> normals, Vector3 farPoint)
    {
        Seam seam = new();
        seam.Add(0, Vector3.zero, farSide: false);
        seam.Add(1, farPoint, farSide: true);
        seam.Join(normals);
        return normals;
    }
}
