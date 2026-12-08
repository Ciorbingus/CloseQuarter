using System.Numerics;
using CloseQuarter.Client.Graphics;

namespace CloseQuarter.Client.Managers;

public class LightManager
{
    public const int MaxPointLights = 8;

    public Light SunLight { get; set; } = Light.CreateDirectional(new Vector3(0.45f, 1.0f, 0.35f));
    public List<Light> PointLights { get; } = new();

    public void SetDirectionalLight(Vector3 direction, Vector3? color = null, float intensity = 1.0f, float ambient = 0.35f)
    {
        SunLight = Light.CreateDirectional(direction, color, intensity, ambient);
    }

    public Light AddPointLight(Vector3 position, Vector3? color = null, float intensity = 1.5f, float range = 18.0f)
    {
        var light = Light.CreatePoint(position, color, intensity, range);
        if (PointLights.Count < MaxPointLights)
        {
            PointLights.Add(light);
        }
        return light;
    }

    public void ClearPointLights() => PointLights.Clear();

    public void ApplyToShader(MyShader shader, ShadowMap? shadowMap, Vector3 cameraPos)
    {
        shader.Use();
        shader.SetUniform("uViewPos", cameraPos);

        Vector3 sunDir = SunLight.Enabled ? Vector3.Normalize(SunLight.Direction) : Vector3.UnitY;
        Vector3 sunColor = SunLight.Enabled ? SunLight.Color * SunLight.Intensity : Vector3.Zero;

        shader.SetUniform("uDirLight.direction", sunDir);
        shader.SetUniform("uDirLight.color", sunColor);
        shader.SetUniform("uDirLight.ambient", SunLight.Enabled ? SunLight.AmbientStrength : 0.15f);

        if (shadowMap != null)
        {
            shadowMap.LightDirection = sunDir;
            shader.SetUniform("uLightSpaceMatrix", shadowMap.LightSpaceMatrix);
        }

        int activeCount = 0;
        for (int i = 0; i < PointLights.Count && activeCount < MaxPointLights; i++)
        {
            var pl = PointLights[i];
            if (!pl.Enabled) continue;

            string prefix = $"uPointLights[{activeCount}]";
            shader.SetUniform($"{prefix}.position", pl.Position);
            shader.SetUniform($"{prefix}.color", pl.Color * pl.Intensity);
            shader.SetUniform($"{prefix}.constant", pl.Constant);
            shader.SetUniform($"{prefix}.linear", pl.Linear);
            shader.SetUniform($"{prefix}.quadratic", pl.Quadratic);
            activeCount++;
        }

        shader.SetUniform("uPointLightCount", activeCount);
    }
}