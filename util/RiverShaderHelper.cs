using Godot;

namespace Bakneko.Waterways;

public static class RiverShaderHelper
{
    public static void SetStandardMaterialShader(ShaderMaterial material, ShaderType shaderType)
    {
        switch (shaderType)
        {
            case ShaderType.Water:
                material.Shader = ResourceLoader.Load<Shader>(WaterwaysPaths.Resolve("shaders/river.gdshader"));
                material.Shader.ResourceLocalToScene = true;
                material.SetShaderParameter("normal_bump_texture", ResourceLoader.Load<Texture>(WaterwaysPaths.Resolve("textures/water_normal_bump.png")));
                break;

            case ShaderType.None:
                material.Shader = null;
                break;
        }
    }
}
