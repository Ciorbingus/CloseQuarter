using System.Numerics;
using Silk.NET.OpenGL;

namespace CloseQuarter.Client.Graphics;

public class ModelInstance
{
    public MyMesh Mesh { get; }
    public uint TextureId { get; set; }
    public Vector3 ColorTint { get; set; } = Vector3.One;

    public Vector3 Position { get; set; } = Vector3.Zero;
    public Vector3 RotationDegrees { get; set; } = Vector3.Zero;
    public Vector3 Scale { get; set; } = Vector3.One;

    public ModelInstance(MyMesh mesh, uint textureId = 0)
    {
        Mesh = mesh;
        TextureId = textureId;
    }

    public Matrix4x4 GetModelMatrix()
    {
        float radX = MathF.PI / 180f * RotationDegrees.X;
        float radY = MathF.PI / 180f * RotationDegrees.Y;
        float radZ = MathF.PI / 180f * RotationDegrees.Z;

        return Matrix4x4.CreateScale(Scale)
             * Matrix4x4.CreateFromYawPitchRoll(radY, radX, radZ)
             * Matrix4x4.CreateTranslation(Position);
    }
}