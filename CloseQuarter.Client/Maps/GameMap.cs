using Silk.NET.OpenGL;
using System.Numerics;

using CloseQuarter.Client.Graphics;
using CloseQuarter.Client.Managers;

namespace CloseQuarter.Client.Models;

public abstract class GameMap : IDisposable
{
    protected GL Gl;

    public Background? Background { get; protected set; }
    public Ground? Ground { get; protected set; }
    public Ring? Ring { get; protected set; }

    public MyTexture? RingTexture { get; protected set; }
    public MyTexture? GroundTexture { get; protected set; }
    public MyShader? MapShader { get; protected set; }

    public PropManager? Props { get; protected set; }
    public LightManager Lights { get; } = new();

    public string MapName { get; protected set; } = "Base Map";
    public float RingRadius { get; protected set; } = 7.0f;

    private uint _whiteFallbackTex;

    public string BgmFilePath = "";


    protected GameMap(GL gl)
    {
        Gl = gl;
    }

    public abstract void LoadResources();

    public virtual void RenderShadowCasters(MyShader depthShader)
    {
        if (Props == null) return;

        depthShader.Use();
        foreach (var prop in Props.Props)
        {
            depthShader.SetUniform("uModel", prop.GetModelMatrix());
            prop.Mesh.Draw();
        }
    }

    public virtual void Render(Matrix4x4 view, Matrix4x4 projection, Vector3 cameraPos, ShadowMap? shadowMap = null)
    {
        Background?.Render();

        Gl.Enable(EnableCap.DepthTest);

        if (MapShader != null)
        {
            Lights.ApplyToShader(MapShader, shadowMap, cameraPos);
            MapShader.SetUniform("uTexture", 0);
            MapShader.SetUniform("uColorTint", Vector3.One);

            if (shadowMap != null)
            {
                Gl.ActiveTexture(TextureUnit.Texture1);
                Gl.BindTexture(TextureTarget.Texture2D, shadowMap.DepthTexture);
                MapShader.SetUniform("uShadowMap", 1);
            }

            if (Ground != null && GroundTexture != null)
            {
                GroundTexture.Bind(TextureUnit.Texture0);
                Ground.Render(MapShader, view, projection);
            }

            if (Ring != null && RingTexture != null)
            {
                RingTexture.Bind(TextureUnit.Texture0);
                Ring.Render(MapShader, view, projection);
            }

            RenderProps(view, projection);
        }
    }

    protected virtual void RenderProps(Matrix4x4 view, Matrix4x4 projection)
    {
        if (Props == null || MapShader == null) return;

        MapShader.Use();
        MapShader.SetUniform("uView", view);
        MapShader.SetUniform("uProjection", projection);

        uint fallbackTex = GetOrCreateWhiteTexture();

        foreach (var prop in Props.Props)
        {
            MapShader.SetUniform("uModel", prop.GetModelMatrix());

            foreach (var subMesh in prop.Mesh.SubMeshes)
            {
                Vector3 finalTint = subMesh.Material.DiffuseColor * prop.ColorTint;
                MapShader.SetUniform("uColorTint", finalTint);

                uint activeTex = subMesh.Material.DiffuseTextureId != 0
                    ? subMesh.Material.DiffuseTextureId
                    : (prop.TextureId != 0 ? prop.TextureId : fallbackTex);

                Gl.ActiveTexture(TextureUnit.Texture0);
                Gl.BindTexture(TextureTarget.Texture2D, activeTex);

                subMesh.Draw();
            }
        }

        MapShader.SetUniform("uColorTint", Vector3.One);
    }

    private uint GetOrCreateWhiteTexture()
    {
        if (_whiteFallbackTex != 0) return _whiteFallbackTex;

        _whiteFallbackTex = Gl.GenTexture();
        Gl.BindTexture(TextureTarget.Texture2D, _whiteFallbackTex);
        unsafe
        {
            byte* white = stackalloc byte[4] { 255, 255, 255, 255 };
            Gl.TexImage2D(TextureTarget.Texture2D, 0, InternalFormat.Rgba, 1, 1, 0, PixelFormat.Rgba, PixelType.UnsignedByte, white);
        }
        Gl.BindTexture(TextureTarget.Texture2D, 0);
        return _whiteFallbackTex;
    }

    public virtual void Dispose()
    {
        Background?.Dispose();
        Ground?.Dispose();
        Ring?.Dispose();
        MapShader?.Dispose();
        RingTexture?.Dispose();
        GroundTexture?.Dispose();
        Props?.Dispose();

        if (_whiteFallbackTex != 0)
        {
            Gl.DeleteTexture(_whiteFallbackTex);
            _whiteFallbackTex = 0;
        }
    }
}