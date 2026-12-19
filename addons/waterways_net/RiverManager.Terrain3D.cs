using Godot;
using Waterways.Util;

namespace Waterways;

/// <summary>
/// Terrain3D integration for RiverManager. The addon does not reference
/// Terrain3D types at compile time; it talks to Terrain3D through its GDExtension
/// API so it keeps working in projects without Terrain3D.
/// </summary>
public partial class RiverManager
{
    private NodePath _terrain3DPath = new();
    private float _terrain3DSurfaceOffset = 0.05f;

    /// <summary>
    /// Optional Terrain3D node path. Leave empty to search the edited/current scene
    /// for the first Terrain3D node.
    /// </summary>
    [Export]
    public NodePath Terrain3DPath
    {
        get => _terrain3DPath;
        set => _terrain3DPath = value;
    }

    /// <summary>Height added to the terrain surface for the river mesh's control points.</summary>
    [Export(PropertyHint.Range, "-10,10,0.01")]
    public float Terrain3DSurfaceOffset
    {
        get => _terrain3DSurfaceOffset;
        set => _terrain3DSurfaceOffset = value;
    }

    /// <summary>
    /// Sets each Curve point's Y to the Terrain3D surface height at its global XZ
    /// plus Terrain3DSurfaceOffset. Returns the number of points updated. Points
    /// outside loaded regions or on holes are left unchanged and a warning is
    /// printed. This only aligns the water surface; it does not sculpt the terrain.
    /// </summary>
    public int SnapCurveToTerrain3D()
    {
        var terrain = ResolveTerrain3D();
        if (terrain == null)
        {
            GD.PushWarning(
                "RiverManager: Terrain3D not found. Install Terrain3D or set Terrain3DPath before calling SnapCurveToTerrain3D().");
            return 0;
        }

        var curve = Curve;
        if (curve == null)
        {
            return 0;
        }

        var changed = 0;
        var skipped = 0;
        for (var i = 0; i < curve.PointCount; i++)
        {
            var localPoint = curve.GetPointPosition(i);
            var globalPoint = ToGlobal(localPoint);
            if (!Terrain3DCompat.TryGetSurfaceHeight(terrain, globalPoint, out var height))
            {
                skipped++;
                continue;
            }

            globalPoint.Y = height + Terrain3DSurfaceOffset;
            curve.SetPointPosition(i, ToLocal(globalPoint));
            changed++;
        }

        if (changed > 0)
        {
            UpdateMesh();
        }

        if (skipped > 0)
        {
            GD.PushWarning(
                $"RiverManager: SnapCurveToTerrain3D skipped {skipped} point(s) outside loaded Terrain3D regions or on holes.");
        }

        return changed;
    }

    private Node ResolveTerrain3D()
    {
        if (!Terrain3DPath.IsEmpty)
        {
            var byPath = GetNodeOrNull<Node>(Terrain3DPath);
            if (byPath != null && byPath.GetClass() == Terrain3DCompat.Terrain3DClass)
            {
                return byPath;
            }
        }

        return Terrain3DCompat.FindTerrain3D(this);
    }
}
