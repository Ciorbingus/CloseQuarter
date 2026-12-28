using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using Silk.NET.Input;
using System.Drawing;
using System.Numerics;

using CloseQuarter.Client.Managers;
using CloseQuarter.Client.Graphics;
using CloseQuarter.Client.Models;
using CloseQuarter.Client.MapComponents;
using CloseQuarter.Client.GUI;
using CloseQuarter.Client.Maps;

namespace CloseQuarter.Client.Screens;

public abstract class CombatScreen : Screen
{
    protected readonly CombatManager Combat = new();
    protected readonly MatchHudUI Hud = new();

    protected GameMap? CurrentMap;
    protected Camera? Camera;
    protected MyShader? PlayerShader;

    protected ShadowMap? ShadowMap;
    protected MyShader? DepthShader;

    protected Player? Player1;
    protected Player? Player2;

    protected readonly Vector3 P1StartPos = new(-2.5f, 0.0f, 0f);
    protected readonly Vector3 P2StartPos = new(2.5f, 0.0f, 0f);
    protected readonly Vector3 P1StartRot = new(0.0f, 90.0f, 0.0f);
    protected readonly Vector3 P2StartRot = new(0.0f, -90.0f, 0.0f);

    protected readonly InputManager P1Input = new();
    protected readonly InputManager P2Input = new();
    protected IKeyboard? Keyboard;

    protected const float FixedDeltaTime = 1.0f / 60.0f;
    protected float TotalGameTime = 0f;

    protected bool BgmSoundOn = true;
    protected string BgmFilePath = "";
    private bool _bgmStarted = false;
    private bool _wasEscapePressedLastFrame = false;

    public override void OnLoad(GL gl, IWindow window)
    {
        base.OnLoad(gl, window);

        IInputContext inputContext = Program.InputContext;
        if (inputContext != null && inputContext.Keyboards.Count > 0)
        {
            Keyboard = inputContext.Keyboards[0];
            P1Input.Initialize(inputContext);
            P2Input.Initialize(inputContext);
        }

        CurrentMap = CreateMap();
        CurrentMap?.LoadResources();

        if (CurrentMap != null && CurrentMap.BgmFilePath != "")
        {
            BgmFilePath = CurrentMap.BgmFilePath;
        }

        float aspectRatio = (float)Window.Size.X / Window.Size.Y;
        Camera = new Camera(aspectRatio);

        PlayerShader = MyShader.FromFiles(Gl, "Shaders/lit.vert", "Shaders/lit.frag");

        ShadowMap = new ShadowMap(Gl, 2048);
        DepthShader = MyShader.FromFiles(Gl, "Shaders/depth.vert", "Shaders/depth.frag");

        ConfigureFighters();
    }

    protected abstract GameMap CreateMap();
    protected abstract void ConfigureFighters();

    protected virtual void OnEscapePressed()
    {
        Combat.TogglePause();
    }

    protected void HandleEscapeInput()
    {
        bool isEscapePressed = Keyboard != null && Keyboard.IsKeyPressed(Key.Escape);
        if (isEscapePressed && !_wasEscapePressedLastFrame)
        {
            OnEscapePressed();
        }
        _wasEscapePressedLastFrame = isEscapePressed;
    }

    protected void HandleBgmAudio()
    {
        if (!_bgmStarted && BgmSoundOn)
        {
            AudioManager.PlayBGM(BgmFilePath, 0.3f);
            _bgmStarted = true;
        }

        if (Combat.IsGameOver)
        {
            AudioManager.StopBGM();
        }
    }

    protected void UpdateVictoryCamera(float dt)
    {
        if (Camera == null) return;

        Player? winner = Player1?.CurrentState == PlayerState.Victory ? Player1 :
                        (Player2?.CurrentState == PlayerState.Victory ? Player2 : null);

        if (winner != null)
        {
            Camera.UpdateVictoryCinematic(winner.Position, dt);
        }
    }

    protected void DrawScene()
    {
        if (Camera == null || PlayerShader == null) return;

        Matrix4x4 view = Camera.GetViewMatrix();
        Matrix4x4 projection = Camera.GetProjectionMatrix();

        if (ShadowMap != null && DepthShader != null && CurrentMap != null)
        {
            ShadowMap.LightDirection = CurrentMap.Lights.SunLight.Direction;
            ShadowMap.UpdateLightMatrix(Vector3.Zero, 22.0f);

            ShadowMap.BeginShadowPass();
            DepthShader.Use();
            DepthShader.SetUniform("uLightSpaceMatrix", ShadowMap.LightSpaceMatrix);

            CurrentMap.RenderShadowCasters(DepthShader);

            Player1?.Render(DepthShader, view, projection);
            Player2?.Render(DepthShader, view, projection);

            ShadowMap.EndShadowPass((uint)Window.Size.X, (uint)Window.Size.Y);
        }

        CurrentMap?.Render(view, projection, Camera.Position, ShadowMap);

        Gl.Enable(EnableCap.DepthTest);

        if (CurrentMap != null)
        {
            CurrentMap.Lights.ApplyToShader(PlayerShader, ShadowMap, Camera.Position);
            PlayerShader.SetUniform("uTexture", 0);
            PlayerShader.SetUniform("uColorTint", Vector3.One);

            if (ShadowMap != null)
            {
                Gl.ActiveTexture(TextureUnit.Texture1);
                Gl.BindTexture(TextureTarget.Texture2D, ShadowMap.DepthTexture);
                PlayerShader.SetUniform("uShadowMap", 1);
            }
        }

        Player1?.Render(PlayerShader, view, projection);
        Player2?.Render(PlayerShader, view, projection);
    }

    protected void RenderHud(
        bool isOnline = false,
        bool showInteractiveWinnerMenu = false,
        Action? onRestart = null,
        Action? onQuit = null)
    {
        Hud.Render(
            combat: Combat,
            p1Name: Player1?.DisplayName ?? "PLAYER 1",
            p2Name: Player2?.DisplayName ?? "PLAYER 2",
            p1State: Player1?.CurrentState ?? PlayerState.Idle,
            p2State: Player2?.CurrentState ?? PlayerState.Idle,
            windowWidth: Window.Size.X,
            windowHeight: Window.Size.Y,
            isOnline: isOnline,
            showInteractiveWinnerMenu: showInteractiveWinnerMenu,
            onResume: () => Combat.TogglePause(),
            onRestart: onRestart,
            onQuit: onQuit
        );
    }

    protected virtual void ResetMatchState()
    {
        TotalGameTime = 0f;
        Combat.ResetFullMatch();

        if (BgmSoundOn)
        {
            AudioManager.PlayBGM(BgmFilePath, 0.3f);
        }

        Player1?.ResetToDefaultState(P1StartPos, P1StartRot);
        Player2?.ResetToDefaultState(P2StartPos, P2StartRot);

        P1Input.Reset();
        P2Input.Reset();

        if (Camera != null)
        {
            Camera.Position = new Vector3(0.0f, 5.0f, 15.0f);
        }
    }

    public override void OnResize(Silk.NET.Maths.Vector2D<int> newSize)
    {
        base.OnResize(newSize);
        if (newSize.Y > 0 && Camera != null)
        {
            Camera.UpdateAspectRatio((float)newSize.X / newSize.Y);
        }
    }

    public override void OnUnload()
    {
        Player1?.Dispose();
        Player2?.Dispose();
        PlayerShader?.Dispose();
        ShadowMap?.Dispose();
        DepthShader?.Dispose();
        CurrentMap?.Dispose();
    }
}