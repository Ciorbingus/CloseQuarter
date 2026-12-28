using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using Silk.NET.Input;
using System.Drawing;
using ImGuiNET;
using System.Numerics;

using CloseQuarter.Client.Managers;
using CloseQuarter.Client.Graphics;
using CloseQuarter.Client.Models;
using CloseQuarter.Client.Maps;
using CloseQuarter.Client.MapComponents;

namespace CloseQuarter.Client.Screens;

public class TestScreen : CombatScreen
{
    private readonly string _soundEffect = "CloseQuarter.Client/Audio/boom.wav";

    private float _cameraSpeed = 5.0f;
    private float _cameraRotationSpeed = 30.0f;
    public bool toggleCamera = false;

    private bool _showHitboxes = true;
    private DebugRenderer? _debugRenderer;

    private float _accumulator = 0.0f;
    private readonly InputManager _cameraInput = new();

    protected override GameMap CreateMap() => new VillageMap(Gl);

    public override void OnLoad(GL gl, IWindow window)
    {
        base.OnLoad(gl, window);

        IInputContext inputContext = Program.InputContext;
        if (inputContext != null && inputContext.Keyboards.Count > 0)
        {
            _cameraInput.Initialize(inputContext);
        }
        else
        {
            Console.WriteLine("[Input Error] No keyboard found. Input will not work.");
        }

        try
        {
            _debugRenderer = new DebugRenderer(Gl, segments: 32);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OpenGL Error] Failed to initialize DebugRenderer: {ex.Message}");
        }
    }

    protected override void ConfigureFighters()
    {
        try
        {
            Player1 = Player.CreateFromRoster(Gl, "bobi");
            if (Player1 != null)
            {
                Player1.ConfigureControls(Key.D, Key.A, Key.W, Key.S, Key.Z, Key.X);
                Player1.ResetToDefaultState(P1StartPos, P1StartRot);
            }

            Player2 = Player.CreateFromRoster(Gl, "toma");
            if (Player2 != null)
            {
                Player2.ConfigureControls(Key.Right, Key.Left, Key.Up, Key.Down, Key.K, Key.L);
                Player2.ResetToDefaultState(P2StartPos, P2StartRot);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OpenGL Error] Failed to load players: {ex.Message}");
        }
    }

    public override void OnUpdate(double deltaTime)
    {
        float dt = (float)deltaTime;
        HandleEscapeInput();
        HandleBgmAudio();

        if (Player1 == null || Player2 == null) return;

        Combat.UpdateMatch(dt, Player1, Player2);

        if (Combat.CurrentState is MatchState.Running or MatchState.Starting or MatchState.RoundOver or MatchState.P1Wins or MatchState.P2Wins)
        {
            TotalGameTime += dt;
            _accumulator = Math.Min(_accumulator + dt, 0.1f);

            while (_accumulator >= FixedDeltaTime)
            {
                if (Combat.CurrentState == MatchState.Running)
                {
                    GetInput(FixedDeltaTime);
                }

                Combat.ProcessFixedUpdate(Player1, Player2, FixedDeltaTime);
                _accumulator -= FixedDeltaTime;
            }

            if (Camera != null)
            {
                if (Combat.CurrentState is MatchState.RoundOver or MatchState.P1Wins or MatchState.P2Wins)
                {
                    UpdateVictoryCamera(dt);
                }
                else if (toggleCamera)
                {
                    Camera.UpdateDynamic(Player1.Position, Player2.Position, dt);
                }
            }
        }
    }

    private void GetInput(double deltaTime)
    {
        Vector3 camPos = Camera?.Position ?? Vector3.Zero;

        if (Player1 != null) P1Input.ProcessInput(Player1, camPos, TotalGameTime);
        if (Player2 != null) P2Input.ProcessInput(Player2, camPos, TotalGameTime);

        if (Camera != null && !toggleCamera)
        {
            _cameraInput.ProcessCameraInput(Camera, (float)deltaTime, _cameraRotationSpeed, _cameraSpeed);
        }
    }

    public override void OnRender(double deltaTime)
    {
        Gl.ClearColor(Color.FromArgb(255, 25, 30, 45));
        Gl.Clear((uint)(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit));

        DrawScene();

        if (_showHitboxes && _debugRenderer != null && Camera != null && PlayerShader != null)
        {
            DrawDebugHitboxes(Camera.GetViewMatrix(), Camera.GetProjectionMatrix());
        }

        DrawDebugEngineUI();

        RenderHud(
            isOnline: false,
            showInteractiveWinnerMenu: true,
            onRestart: ResetMatchState,
            onQuit: () => ScreenManager.ChangeScreen(new MainMenuScreen())
        );

        P1Input.DrawInputHistoryUI("P1 Inputs", new Vector2(20, 120));
    }

    private void DrawDebugHitboxes(Matrix4x4 view, Matrix4x4 projection)
    {
        if (PlayerShader == null || _debugRenderer == null) return;

        if (Player1 != null)
        {
            _debugRenderer.DrawPlayerHitbox(PlayerShader, Player1, view, projection);
            if (Player1.IsAttackInActiveFrames())
            {
                var (punchPos, punchRadius) = Player1.GetPunchHitbox();
                _debugRenderer.DrawPunchHitbox(PlayerShader, punchPos, punchRadius, view, projection);
            }
        }

        if (Player2 != null)
        {
            _debugRenderer.DrawPlayerHitbox(PlayerShader, Player2, view, projection);
            if (Player2.IsAttackInActiveFrames())
            {
                var (punchPos, punchRadius) = Player2.GetPunchHitbox();
                _debugRenderer.DrawPunchHitbox(PlayerShader, punchPos, punchRadius, view, projection);
            }
        }
    }

    private void DrawDebugEngineUI()
    {
        ImGui.Begin("Debug Engine");
        ImGui.Text($"FPS: {1.0 / ImGui.GetIO().DeltaTime:F0}");
        ImGui.Text($"Match State: {Combat.CurrentState}");
        ImGui.Text($"Current Round: {Combat.CurrentRound}");
        ImGui.Separator();

        ImGui.Text($"Camera Position: X: {Camera?.Position.X:F2}, Y: {Camera?.Position.Y:F2}, Z: {Camera?.Position.Z:F2}");

        float p1Hp = Combat.P1Health;
        float p2Hp = Combat.P2Health;
        if (ImGui.SliderFloat("P1 Health", ref p1Hp, 0f, CombatManager.MaxHealth)) Combat.P1Health = p1Hp;
        if (ImGui.SliderFloat("P2 Health", ref p2Hp, 0f, CombatManager.MaxHealth)) Combat.P2Health = p2Hp;

        if (ImGui.Button("Reset Health")) Combat.ResetRound();
        if (ImGui.Button("Reset Timer")) Combat.MatchTimer = 90f;
        if (ImGui.Button("Play SFX")) AudioManager.PlaySFX(_soundEffect, 0.3f);

        if (ImGui.Button("Toggle Camera Mode")) toggleCamera = !toggleCamera;
        ImGui.Text($"Camera Mode: {(toggleCamera ? "Automatic" : "Manual")}");

        if (ImGui.Button("Reset Full Game")) ResetMatchState();

        if (ImGui.Button("Toggle BGM"))
        {
            BgmSoundOn = !BgmSoundOn;
            if (BgmSoundOn) AudioManager.PlayBGM(BgmFilePath, 0.3f);
            else AudioManager.StopBGM();
        }

        ImGui.SliderFloat("Camera Speed", ref _cameraSpeed, 0f, 100f);
        ImGui.SliderFloat("Camera Rotation Speed", ref _cameraRotationSpeed, 0f, 15000f);
        if (ImGui.Button("Reset Camera") && Camera != null)
        {
            Camera = new Camera((float)Window.Size.X / Window.Size.Y);
        }

        if (ImGui.Button("Toggle Hitboxes")) _showHitboxes = !_showHitboxes;

        ImGui.Text($"Player 1 Position: X: {Player1?.Position.X:F2}, Y: {Player1?.Position.Y:F2}, Z: {Player1?.Position.Z:F2}");
        ImGui.Text($"Player 2 Position: X: {Player2?.Position.X:F2}, Y: {Player2?.Position.Y:F2}, Z: {Player2?.Position.Z:F2}");
        ImGui.Text($"Player 1 State: {Player1?.CurrentState}");
        ImGui.Text($"Player 2 State: {Player2?.CurrentState}");

        ImGui.End();
    }

    public override void OnUnload()
    {
        _debugRenderer?.Dispose();
        base.OnUnload();
    }
}