using Silk.NET.Input;
using System.Drawing;
using Silk.NET.OpenGL;
using CloseQuarter.Client.Graphics;
using CloseQuarter.Client.Managers;
using CloseQuarter.Client.Models;
using CloseQuarter.Client.Maps;
using CloseQuarter.Client.MapComponents;

namespace CloseQuarter.Client.Screens;

public class VersusMatchScreen : CombatScreen
{
    private readonly string _p1CharId;
    private readonly string _p2CharId;
    private readonly GameMap _selectedMap;
    private float _accumulator = 0.0f;

    public VersusMatchScreen(string p1CharId, string p2CharId, GameMap map)
    {
        _p1CharId = p1CharId;
        _p2CharId = p2CharId;
        _selectedMap = map;
    }

    protected override GameMap CreateMap() => _selectedMap;

    protected override void ConfigureFighters()
    {
        Player1 = Player.CreateFromRoster(Gl, _p1CharId);
        if (Player1 != null)
        {
            Player1.ConfigureControls(Key.D, Key.A, Key.W, Key.S, Key.F, Key.G);
            Player1.ResetToDefaultState(P1StartPos, P1StartRot);
        }

        Player2 = Player.CreateFromRoster(Gl, _p2CharId);
        if (Player2 != null)
        {
            Player2.ConfigureControls(Key.Right, Key.Left, Key.Up, Key.Down, Key.K, Key.L);
            Player2.ResetToDefaultState(P2StartPos, P2StartRot);
        }
    }

    public override void OnUpdate(double deltaTime)
    {
        float dt = (float)deltaTime;
        HandleEscapeInput();
        HandleBgmAudio();

        if (Player1 == null || Player2 == null) return;

        Combat.UpdateMatch(dt, Player1, Player2);

        if (Combat.CurrentState is MatchState.P1Wins or MatchState.P2Wins)
        {
            UpdateVictoryCamera(dt);
            if (Combat.IsMatchTransitionReady)
            {
                ScreenManager.ChangeScreen(new VersusSelectionScreen());
                return;
            }
        }

        if (Combat.CurrentState is MatchState.Running or MatchState.Starting or MatchState.RoundOver or MatchState.P1Wins or MatchState.P2Wins)
        {
            TotalGameTime += dt;
            _accumulator = Math.Min(_accumulator + dt, 0.1f);

            while (_accumulator >= FixedDeltaTime)
            {
                if (Combat.CurrentState == MatchState.Running)
                {
                    var camPos = Camera?.Position ?? System.Numerics.Vector3.Zero;
                    P1Input.ProcessInput(Player1, camPos, TotalGameTime);
                    P2Input.ProcessInput(Player2, camPos, TotalGameTime);
                }

                Combat.ProcessFixedUpdate(Player1, Player2, FixedDeltaTime);
                _accumulator -= FixedDeltaTime;
            }

            if (Camera != null)
            {
                if (Combat.CurrentState == MatchState.RoundOver) UpdateVictoryCamera(dt);
                else if (Combat.CurrentState is not (MatchState.P1Wins or MatchState.P2Wins))
                    Camera.UpdateDynamic(Player1.Position, Player2.Position, dt);
            }
        }
    }

    public override void OnRender(double deltaTime)
    {
        Gl.ClearColor(Color.FromArgb(255, 25, 30, 45));
        Gl.Clear((uint)(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit));

        DrawScene();
        RenderHud(
            isOnline: false,
            onRestart: ResetMatchState,
            onQuit: () => ScreenManager.ChangeScreen(new MainMenuScreen())
        );
    }
}