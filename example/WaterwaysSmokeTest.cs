using Godot;

namespace Bakneko.Waterways;

/// <summary>
/// Headless smoke test for the Godot 4.8 fork: creates a RiverManager and a
/// RiverFloatSystem in code, waits for the deferred mesh update, then checks the
/// generated mesh and the water-height/flow-direction queries.
/// Run: godot --headless --path . res://addons/godot-waterways/example/smoke_test.tscn
/// </summary>
public partial class WaterwaysSmokeTest : Node
{
    private int _failures;

    private void Check(bool condition, string message)
    {
        GD.Print((condition ? "PASS: " : "FAIL: ") + message);
        if (!condition)
        {
            _failures++;
        }
    }

    public override async void _Ready()
    {
        var river = new RiverManager { Name = "SmokeRiver" };
        AddChild(river);

        var curve = new Curve3D();
        curve.AddPoint(new Vector3(0, 0, 0));
        curve.AddPoint(new Vector3(0, 0, 12));
        river.Curve = curve;
        river.PointWidths = new Godot.Collections.Array<float> { 2.0f, 2.0f };

        var floatSystem = new RiverFloatSystem { Name = "RiverFloatSystem", DefaultHeight = -999.0f };
        river.AddChild(floatSystem);

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        MeshInstance3D meshInstance = null;
        foreach (var child in river.GetChildren())
        {
            if (child is MeshInstance3D meshChild)
            {
                meshInstance = meshChild;
                break;
            }
        }

        Check(meshInstance != null, "RiverManager creates a MeshInstance3D child");
        Check(meshInstance?.Mesh is ArrayMesh, "River mesh is an ArrayMesh");
        Check(meshInstance?.Mesh?.GetSurfaceCount() > 0, "River mesh has a surface");

        river.UpdateMesh();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

        var waterHeight = floatSystem.GetWaterHeight(new Vector3(0, 0, 6));
        Check(Mathf.Abs(waterHeight - 0.0f) < 0.5f, $"GetWaterHeight at river centre is near 0 (got {waterHeight:F2})");

        var flow = floatSystem.GetWaterFlowDirection(new Vector3(0, 0, 6));
        Check(flow.Dot(Vector3.Back) > 0.9f, $"GetWaterFlowDirection points along +Z (got {flow})");

        // Without Terrain3D installed, this must fail gracefully (0 points, warning), not throw.
        Check(river.HasMethod("SnapCurveToTerrain3D"), "RiverManager exposes SnapCurveToTerrain3D to Godot (undoable menu path)");
        Check(river.SnapCurveToTerrain3D() == 0, "SnapCurveToTerrain3D without Terrain3D returns 0 safely");

        GD.Print(_failures == 0 ? "WATERWAYS_SMOKE_PASS" : $"WATERWAYS_SMOKE_FAIL: {_failures}");
        GetTree().Quit(_failures == 0 ? 0 : 1);
    }
}
