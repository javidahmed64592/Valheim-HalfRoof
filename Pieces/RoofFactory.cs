using System.Collections.Generic;
using System.Linq;

using BepInEx.Logging;

using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;

using UnityEngine;
using UnityEngine.Rendering;

namespace HalfRoof.Pieces;

/// <summary>
/// Makes the smaller roofs from copies of the game's and adds them to the hammer. Corners are scaled as a whole. The
/// meshes of slopes and ridges are cut, and what isn't their normal look (colliders, snow, debris) is scaled.
/// </summary>
internal sealed class RoofFactory(ManualLogSource log)
{
    private const float CornerScale = 0.5f;

    private readonly ManualLogSource _log = log;
    private readonly MeshReader _reader = new();

    /// <summary>A dedicated server draws nothing, so it only needs the colliders and snap points.</summary>
    private static bool HasGraphics => SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;

    /// <summary>Builds one piece and adds it to the hammer.</summary>
    public void Build(RoofDefinition definition)
    {
        GameObject source = PrefabManager.Instance.GetPrefab(definition.Source);
        if (source == null)
        {
            _log.LogError("The game has no " + definition.Source + ", so there is no " + definition.Name + ".");
            return;
        }

        GameObject roof = PrefabManager.Instance.CreateClonedPrefab(definition.Name, source);
        if (definition.Size == RoofSize.QuarterCorner)
        {
            ScaleCorner(roof.transform);
        }
        else
        {
            HalveSlope(roof, definition);
        }

        // These remember how big the meshes were.
        foreach (LODGroup lod in roof.GetComponentsInChildren<LODGroup>(true))
        {
            lod.RecalculateBounds();
        }

        Piece original = source.GetComponent<Piece>();
        Sprite icon = HasGraphics ? RoofIcon.Render(roof, definition) : null;
        PieceConfig config = new()
        {
            Name = original.m_name + " (" + definition.SizeToken + ")",
            Description = original.m_description,
            Icon = icon ?? original.m_icon,
            PieceTable = "Hammer",
            Category = original.m_category.ToString(),
            CraftingStation = original.m_craftingStation != null ? original.m_craftingStation.name : "",
            Requirements = [.. original.m_resources.Select(resource => new RequirementConfig
            {
                Item = resource.m_resItem.name,
                Amount = definition.Cost(resource.m_amount),
                Recover = resource.m_recover,
            })],
        };
        _ = PieceManager.Instance.AddPiece(new CustomPiece(roof, false, config));
    }

    /// <summary>Frees what was only needed while building.</summary>
    public void Finish()
    {
        _reader.Clear();
    }

    /// <summary>
    /// Cutting a corner breaks up the beam where its two slopes meet, so everything in it is scaled instead. The root
    /// itself keeps its scale, which the game doesn't save.
    /// </summary>
    private static void ScaleCorner(Transform root)
    {
        foreach (Transform child in root)
        {
            child.localPosition *= CornerScale;
            child.localScale *= CornerScale;
        }
    }

    private void HalveSlope(GameObject roof, RoofDefinition definition)
    {
        Transform root = roof.transform;
        List<Transform> snaps = [];
        roof.GetComponent<Piece>().GetSnapPoints(snaps);
        SlopeFrame frame = SlopeFrame.From([.. snaps.Select(snap => snap.localPosition)], definition);
        List<Transform> looks = HasGraphics ? Looks(roof) : [];
        if (HasGraphics && !CutMeshes(root, looks, frame, definition))
        {
            _log.LogWarning("Couldn't read the meshes of " + definition.Source + ", so " + definition.Name + " is squashed instead of cut.");
            looks = [];
        }

        Transform pivot = CreatePivot(root, frame);
        foreach (Transform child in root.Cast<Transform>().Where(child => child != pivot).ToList())
        {
            if (snaps.Contains(child))
            {
                child.localPosition = frame.Map(child.localPosition);
            }
            else if (looks.Contains(child))
            {
                child.localPosition += frame.NewCenter - frame.Center;
            }
            else
            {
                MoveUnder(child, pivot, frame);
            }
        }
    }

    /// <summary>What the piece looks like when it's new, worn and broken.</summary>
    private static List<Transform> Looks(GameObject roof)
    {
        WearNTear wear = roof.GetComponent<WearNTear>();
        return [.. new[] { wear.m_new, wear.m_worn, wear.m_broken }
            .Where(look => look != null)
            .Select(look => look.transform)
            .Distinct()];
    }

    /// <summary>
    /// Cuts every mesh of the looks. False, with nothing changed, when one of them can't be read.
    /// </summary>
    private bool CutMeshes(Transform root, List<Transform> looks, SlopeFrame frame, RoofDefinition definition)
    {
        List<(MeshFilter Filter, Mesh Mesh)> meshes = [.. looks
            .SelectMany(look => look.GetComponentsInChildren<MeshFilter>(true))
            .Where(filter => filter.sharedMesh != null)
            .Select(filter => (filter, _reader.Read(filter.sharedMesh)))];
        if (meshes.Exists(entry => entry.Mesh == null))
        {
            return false;
        }

        List<MeshCutter> cutters = [];
        if (definition.Width != null)
        {
            cutters.Add(new MeshCutter(frame.Center, Vector3.right, frame.Width, definition.Width));
        }

        if (definition.Slope != null)
        {
            cutters.Add(new MeshCutter(frame.Center, frame.Down, frame.Length, definition.Slope));
        }

        foreach ((MeshFilter filter, Mesh mesh) in meshes)
        {
            Matrix4x4 nodeToRoot = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            Mesh cut = cutters.Aggregate(mesh, (current, cutter) => cutter.Cut(current, nodeToRoot));
            if (cut.vertexCount == 0 && filter.TryGetComponent(out MeshRenderer renderer) && !renderer.enabled)
            {
                // A hidden plank that only shows as debris, and was in the part that's cut out.
                Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
                continue;
            }

            filter.sharedMesh = cut;
        }

        return true;
    }

    /// <summary>A node that scales what is under it across the width and down the slope, but not in thickness.</summary>
    private static Transform CreatePivot(Transform root, SlopeFrame frame)
    {
        Transform pivot = new GameObject("HalfRoof_pivot").transform;
        pivot.SetParent(root, false);
        pivot.localPosition = frame.NewCenter;
        pivot.localRotation = frame.Rotation;
        pivot.localScale = frame.Scale;
        return pivot;
    }

    /// <summary>Puts a node under the pivot, where it was on the game's piece before the pivot scales it.</summary>
    private static void MoveUnder(Transform node, Transform pivot, SlopeFrame frame)
    {
        Quaternion toPivot = Quaternion.Inverse(frame.Rotation);
        Vector3 position = toPivot * (node.localPosition - frame.Center);
        Quaternion rotation = toPivot * node.localRotation;
        node.SetParent(pivot, false);
        node.localPosition = position;
        node.localRotation = rotation;
    }
}
