using Godot;

namespace Bakneko.Waterways;

/// <summary>
/// Optional bridge to the Terrain3D GDExtension (TokisanGames).
/// Uses Godot's dynamic API instead of a compile-time reference so this addon
/// still compiles and runs in projects that do not have Terrain3D installed.
/// </summary>
public static class Terrain3DCompat
{
    public const string Terrain3DClass = "Terrain3D";
    private const string DataProperty = "data";
    private const string HasRegionpMethod = "has_regionp";
    private const string GetSurfaceHeightMethod = "get_surface_height";
    private const string GetHeightMethod = "get_height";

    public static bool IsAvailable => ClassDB.ClassExists(Terrain3DClass);

    /// <summary>Finds a Terrain3D node in the given context's edited/current scene.</summary>
    public static Node FindTerrain3D(Node context)
    {
        if (context == null)
        {
            return null;
        }

        var tree = context.GetTree();
        var root = tree?.EditedSceneRoot ?? tree?.CurrentScene ?? context;
        return FindInSubtree(root);
    }

    private static Node FindInSubtree(Node node)
    {
        if (node == null)
        {
            return null;
        }

        if (node.GetClass() == Terrain3DClass)
        {
            return node;
        }

        foreach (var child in node.GetChildren())
        {
            var found = FindInSubtree(child);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>Returns Terrain3D.data (a Terrain3DData), or null when unavailable.</summary>
    public static GodotObject GetData(Node terrain)
    {
        if (terrain == null || terrain.GetClass() != Terrain3DClass)
        {
            return null;
        }

        var value = terrain.Get(DataProperty);
        return value.VariantType == Variant.Type.Object ? value.AsGodotObject() : null;
    }

    private static bool HasRegion(GodotObject data, Vector3 globalPosition)
    {
        if (data == null || !data.HasMethod(HasRegionpMethod))
        {
            return true;
        }

        return data.Call(HasRegionpMethod, globalPosition).AsBool();
    }

    /// <summary>
    /// Reads the rendered terrain height at a global position using Terrain3D's
    /// get_surface_height(), falling back to get_height(). Returns false outside
    /// of loaded regions or when the value is NaN/Inf.
    /// </summary>
    public static bool TryGetSurfaceHeight(Node terrain, Vector3 globalPosition, out float height)
    {
        height = 0.0f;
        var data = GetData(terrain);
        if (data == null || !HasRegion(data, globalPosition))
        {
            return false;
        }

        var method = data.HasMethod(GetSurfaceHeightMethod) ? GetSurfaceHeightMethod : GetHeightMethod;
        if (!data.HasMethod(method))
        {
            return false;
        }

        var value = data.Call(method, globalPosition).AsDouble();
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return false;
        }

        height = (float)value;
        return true;
    }
}
