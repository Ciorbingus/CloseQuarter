using System.Numerics;
using Silk.NET.OpenGL;

namespace CloseQuarter.Client.Graphics;

public class ShadowMap : IDisposable
{
    private readonly GL _gl;
    public uint Fbo { get; }
    public uint DepthTexture { get; }
    public int Size { get; }

    public Vector3 LightDirection { get; set; } = Vector3.Normalize(new Vector3(0.45f, 1.0f, 0.35f));
    public Vector3 LightColor { get; set; } = new Vector3(1.0f, 0.96f, 0.90f);
    public float AmbientStrength { get; set; } = 0.38f;

    public Matrix4x4 LightSpaceMatrix { get; private set; }

    public ShadowMap(GL gl, int size = 2048)
    {
        _gl = gl;
        Size = size;

        Fbo = _gl.GenFramebuffer();
        DepthTexture = _gl.GenTexture();

        _gl.BindTexture(TextureTarget.Texture2D, DepthTexture);
        unsafe
        {
            _gl.TexImage2D(
                TextureTarget.Texture2D,
                0,
                InternalFormat.DepthComponent,
                (uint)Size,
                (uint)Size,
                0,
                PixelFormat.DepthComponent,
                PixelType.Float,
                null
            );
        }

        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToBorder);
        _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToBorder);

        unsafe
        {
            float* borderColor = stackalloc float[4] { 1.0f, 1.0f, 1.0f, 1.0f };
            _gl.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureBorderColor, borderColor);
        }

        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, Fbo);
        _gl.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, TextureTarget.Texture2D, DepthTexture, 0);
        _gl.DrawBuffer(DrawBufferMode.None);
        _gl.ReadBuffer(ReadBufferMode.None);

        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        UpdateLightMatrix();
    }

    public void UpdateLightMatrix(Vector3 focusTarget = default, float orthoSize = 22.0f)
    {
        Vector3 dir = Vector3.Normalize(LightDirection);
        Vector3 lightPos = focusTarget + dir * 25.0f;

        Matrix4x4 lightView = Matrix4x4.CreateLookAt(lightPos, focusTarget, Vector3.UnitY);
        Matrix4x4 lightProjection = Matrix4x4.CreateOrthographicOffCenter(-orthoSize, orthoSize, -orthoSize, orthoSize, 1.0f, 65.0f);

        LightSpaceMatrix = lightView * lightProjection;
    }

    public void BeginShadowPass()
    {
        _gl.Viewport(0, 0, (uint)Size, (uint)Size);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, Fbo);
        _gl.Clear(ClearBufferMask.DepthBufferBit);
        _gl.CullFace(TriangleFace.Front);
    }

    public void EndShadowPass(uint screenWidth, uint screenHeight)
    {
        _gl.CullFace(TriangleFace.Back);
        _gl.BindFramebuffer(FramebufferTarget.Framebuffer, 0);
        _gl.Viewport(0, 0, screenWidth, screenHeight);
    }

    public void Dispose()
    {
        _gl.DeleteTexture(DepthTexture);
        _gl.DeleteFramebuffer(Fbo);
    }
}