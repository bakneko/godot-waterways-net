using System.Reflection;
using Godot;

namespace Bakneko.Waterways;

/// <summary>
/// Resolves the plugin directory from compiled script metadata so the addon
/// works under any folder name inside res://addons.
/// </summary>
public static class WaterwaysPaths
{
    private const string FallbackPluginRoot = "res://addons/godot-waterways";
    private static string _pluginRoot;

    public static string PluginRoot => _pluginRoot ??= ResolvePluginRoot();

    public static string Resolve(string relativePath) => $"{PluginRoot}/{relativePath}";

    private static string ResolvePluginRoot()
    {
        var attributes = typeof(RiverManager).GetCustomAttributes(typeof(ScriptPathAttribute), false);
        foreach (var attribute in attributes)
        {
            if (attribute is ScriptPathAttribute { Path: { Length: > 0 } scriptPath })
            {
                // river/RiverManager.cs -> plugin root
                return scriptPath.GetBaseDir().GetBaseDir();
            }
        }

        return FallbackPluginRoot;
    }
}
