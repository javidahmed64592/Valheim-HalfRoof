using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Rendering;

namespace HalfRoof.Pieces;

/// <summary>
/// Gives meshes that can be read from code. The game ships the darkwood roofs without that, so their vertices and
/// triangles only exist on the graphics card. This copies them back into a new mesh, once per mesh.
/// </summary>
internal sealed class MeshReader
{
    /// <summary>How far, in metres, a copy's size may differ from the size the game gives for the mesh.</summary>
    private const float BoundsTolerance = 0.01f;

    private readonly Dictionary<Mesh, Mesh> _copies = [];

    /// <summary>
    /// The mesh itself when it's readable, otherwise a readable copy. Null when it can't be copied, such as when the
    /// graphics card doesn't give the data back or gives something else.
    /// </summary>
    public Mesh Read(Mesh mesh)
    {
        if (mesh.isReadable)
        {
            return mesh;
        }

        if (!_copies.TryGetValue(mesh, out Mesh copy))
        {
            copy = CopyFromGraphicsCard(mesh);
            _copies[mesh] = copy;
        }

        return copy;
    }

    /// <summary>Frees the copies, once everything made from them is done.</summary>
    public void Clear()
    {
        foreach (Mesh copy in _copies.Values)
        {
            if (copy != null)
            {
                Object.Destroy(copy);
            }
        }

        _copies.Clear();
    }

    private static Mesh CopyFromGraphicsCard(Mesh mesh)
    {
        Mesh copy = new() { name = mesh.name, indexFormat = mesh.indexFormat };
        copy.SetVertexBufferParams(mesh.vertexCount, mesh.GetVertexAttributes());
        for (int stream = 0; stream < mesh.vertexBufferCount; stream++)
        {
            using GraphicsBuffer vertices = mesh.GetVertexBuffer(stream);
            byte[] bytes = ReadAll(vertices);
            copy.SetVertexBufferData(bytes, 0, 0, bytes.Length, stream);
        }

        using (GraphicsBuffer indices = mesh.GetIndexBuffer())
        {
            byte[] bytes = ReadAll(indices);
            copy.SetIndexBufferParams(indices.count, mesh.indexFormat);
            copy.SetIndexBufferData(bytes, 0, 0, bytes.Length);
        }

        copy.subMeshCount = mesh.subMeshCount;
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            copy.SetSubMesh(sub, mesh.GetSubMesh(sub), MeshUpdateFlags.DontRecalculateBounds);
        }

        copy.RecalculateBounds();
        if (IsSameSize(copy.bounds, mesh.bounds))
        {
            return copy;
        }

        Object.Destroy(copy);
        return null;
    }

    private static byte[] ReadAll(GraphicsBuffer buffer)
    {
        byte[] bytes = new byte[buffer.count * buffer.stride];
        buffer.GetData(bytes);
        return bytes;
    }

    private static bool IsSameSize(Bounds a, Bounds b)
    {
        return (a.center - b.center).magnitude < BoundsTolerance && (a.size - b.size).magnitude < BoundsTolerance;
    }
}
