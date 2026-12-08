using System.Numerics;

namespace CloseQuarter.Client.Graphics;

public enum LightType
{
    Directional = 0,
    Point = 1
}

public class Light
{
    public LightType Type { get; set; }
    public bool Enabled { get; set; } = true;

    public Vector3 Position { get; set; } = Vector3.Zero;
    public Vector3 Direction { get; set; } = Vector3.Normalize(new Vector3(0.45f, 1.0f, 0.35f));

    public Vector3 Color { get; set; } = Vector3.One;
    public float Intensity { get; set; } = 1.0f;
    public float AmbientStrength { get; set; } = 0.35f;

    public float Constant { get; set; } = 1.0f;
    public float Linear { get; set; } = 0.09f;
    public float Quadratic { get; set; } = 0.032f;

    public static Light CreateDirectional(
        Vector3 direction,
        Vector3? color = null,
        float intensity = 1.0f,
        float ambientStrength = 0.35f)
    {
        return new Light
        {
            Type = LightType.Directional,
            Direction = Vector3.Normalize(direction),
            Color = color ?? new Vector3(1.0f, 0.96f, 0.90f),
            Intensity = intensity,
            AmbientStrength = ambientStrength
        };
    }

    public static Light CreatePoint(
        Vector3 position,
        Vector3? color = null,
        float intensity = 1.5f,
        float range = 18.0f)
    {
        float linear = 4.5f / Math.Max(range, 1.0f);
        float quadratic = 75.0f / (Math.Max(range, 1.0f) * Math.Max(range, 1.0f));

        return new Light
        {
            Type = LightType.Point,
            Position = position,
            Color = color ?? new Vector3(1.0f, 0.85f, 0.6f),
            Intensity = intensity,
            Constant = 1.0f,
            Linear = linear,
            Quadratic = quadratic
        };
    }
}