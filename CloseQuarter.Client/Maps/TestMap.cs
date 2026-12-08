using System.Numerics;
using Silk.NET.OpenGL;

using CloseQuarter.Client.Graphics;
using CloseQuarter.Client.Managers;
using CloseQuarter.Client.Models;

namespace CloseQuarter.Client.Maps;

public class TestMap : GameMap
{
    public TestMap(GL gl) : base(gl)
    {
        MapName = "Test Arena";
        RingRadius = 7.0f;
        BgmFilePath = "CloseQuarter.Client/Audio/stage1.mp3";
    }

    public override void LoadResources()
    {
        Background = new Background(Gl);
        Background.Initialize("Textures/sky.jpeg");

        GroundTexture = new MyTexture(Gl, "Textures/sand.png");
        RingTexture = new MyTexture(Gl, "Textures/dirt.jpeg");

        MapShader = MyShader.FromFiles(Gl, "Shaders/lit.vert", "Shaders/lit.frag");

        Lights.SetDirectionalLight(
            direction: new Vector3(0.45f, 1.0f, 0.35f),
            color: new Vector3(1.0f, 0.98f, 0.95f),
            intensity: 0.6f,
            ambient: 0.6f
        );

        Lights.AddPointLight(
            position: new Vector3(-6.5f, -3.0f, -5.0f),
            color: new Vector3(1.0f, 0.65f, 0.3f),
            intensity: 1.4f,
            range: 14.0f
        );

        Ground = new Ground(Gl);
        Ground.Initialize(160.0f);

        Props = new PropManager(Gl);

        Props.SpawnProp(
            objPath: "Assets/Models/tree/tree.obj",
            position: new Vector3(-9.5f, 0.0f, -6.0f),
            rotationDegrees: new Vector3(0f, 35f, 0f),
            scale: new Vector3(1.0f)
        );
    }
}