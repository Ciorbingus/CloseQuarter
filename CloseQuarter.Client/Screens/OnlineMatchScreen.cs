using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using Silk.NET.Input;
using System.Drawing;
using System.Numerics;

using CloseQuarter.Client.Managers;
using CloseQuarter.Client.Graphics;
using CloseQuarter.Client.Models;
using CloseQuarter.Client.Networking;
using CloseQuarter.Shared.DTOs;
using CloseQuarter.Client.Maps;
using CloseQuarter.Client.MapComponents;
using CloseQuarter.Shared.Networking;

namespace CloseQuarter.Client.Screens;

public class OnlineMatchScreen : CombatScreen
{
    private RoomStateDTO _roomState;
    private readonly bool _isLocalPlayer1;
    private uint _currentTick = 0;
    private uint _lastAppliedSnapshotTick = 0;

    private bool _pendingReturnToRoom = false;
    private bool _isTransitioningOut = false;
    private bool _hasRequestedMatchEnd = false;
    private float _clientEndMatchTimer = 0f;
    private float _returnFallbackTimer = 0f;

    private float _accumulator = 0.0f;

    private PlayerState _p1PrevRemoteState = PlayerState.Idle;
    private PlayerState _p2PrevRemoteState = PlayerState.Idle;
    private AttackType _p1PrevAttackType = AttackType.None;
    private AttackType _p2PrevAttackType = AttackType.None;

    public OnlineMatchScreen(RoomStateDTO roomState)
    {
        _roomState = roomState;
        _isLocalPlayer1 = _roomState.Player1?.Username == NetworkClient.CurrentUsername;
    }

    protected override GameMap CreateMap() => new TestMap(Gl);

    public override void OnLoad(GL gl, IWindow window)
    {
        base.OnLoad(gl, window);
        Combat.ResetFullMatch();

        NetworkClient.OnRoomStateReceived += HandleRoomStateUpdate;
        UdpRelayClient.Start(NetworkClient.ServerIp, 5001, _roomState.RoomCode, NetworkClient.CurrentUsername);
    }

    protected override void ConfigureFighters()
    {
        string p1Char = _roomState.Player1?.SelectedCharacterId ?? "bobi";
        string p2Char = _roomState.Player2?.SelectedCharacterId ?? "toma";

        Player1 = Player.CreateFromRoster(Gl, p1Char);
        if (Player1 != null)
        {
            Player1.DisplayName = _roomState.Player1?.Username ?? "PLAYER 1";
            Player1.ResetToDefaultState(P1StartPos, P1StartRot);
        }

        Player2 = Player.CreateFromRoster(Gl, p2Char);
        if (Player2 != null)
        {
            Player2.DisplayName = _roomState.Player2?.Username ?? "PLAYER 2";
            Player2.ResetToDefaultState(P2StartPos, P2StartRot);
        }
    }

    protected override void OnEscapePressed()
    {
        if (!_hasRequestedMatchEnd)
        {
            _hasRequestedMatchEnd = true;
            RequestReturnToRoom();
        }
    }

    private void RequestReturnToRoom()
    {
        _ = NetworkClient.SendPacketAsync(PacketType.SetReadyRequest, new SetReadyRequestDTO
        {
            Username = NetworkClient.CurrentUsername,
            RoomCode = _roomState.RoomCode,
            IsReady = false
        });
    }

    private void TransitionBackToLobby()
    {
        if (_isTransitioningOut) return;
        _isTransitioningOut = true;

        NetworkClient.OnRoomStateReceived -= HandleRoomStateUpdate;
        UdpRelayClient.Stop();

        _roomState.IsInMatch = false;
        if (_roomState.Player1 != null) _roomState.Player1.IsReady = false;
        if (_roomState.Player2 != null) _roomState.Player2.IsReady = false;

        ScreenManager.ChangeScreen(new OnlineRoomScreen(_roomState));
    }

    public override void OnUpdate(double deltaTime)
    {
        if (_isTransitioningOut) return;

        if (_pendingReturnToRoom)
        {
            _pendingReturnToRoom = false;
            TransitionBackToLobby();
            return;
        }

        float dt = (float)deltaTime;

        if (_hasRequestedMatchEnd)
        {
            _returnFallbackTimer += dt;
            if (_returnFallbackTimer >= 0.5f)
            {
                TransitionBackToLobby();
                return;
            }
        }

        HandleEscapeInput();
        HandleBgmAudio();

        if (Player1 == null || Player2 == null || Camera == null) return;

        InputFlags localInput = ReadKeyboardInputFlags();
        ushort localFlags = (ushort)localInput;
        _currentTick++;

        if (_isLocalPlayer1)
        {
            UpdateAsHost(dt, localFlags);
        }
        else
        {
            UpdateAsClient(dt, localFlags);
        }

        if (Combat.CurrentState is MatchState.RoundOver or MatchState.P1Wins or MatchState.P2Wins)
        {
            UpdateVictoryCamera(dt);
        }
        else
        {
            Camera.UpdateDynamic(Player1.Position, Player2.Position, dt);
        }

        if (Combat.CurrentState is MatchState.P1Wins or MatchState.P2Wins)
        {
            if (_isLocalPlayer1)
            {
                if (Combat.IsMatchTransitionReady && !_hasRequestedMatchEnd)
                {
                    _hasRequestedMatchEnd = true;
                    RequestReturnToRoom();
                }
            }
            else
            {
                _clientEndMatchTimer += dt;
                if (_clientEndMatchTimer >= 3.5f && !_hasRequestedMatchEnd)
                {
                    _hasRequestedMatchEnd = true;
                    RequestReturnToRoom();
                }
            }
        }
    }

    private void UpdateAsHost(float dt, ushort p1Flags)
    {
        Combat.UpdateMatch(dt, Player1!, Player2!);

        if (Combat.CurrentState is MatchState.Running or MatchState.Starting or MatchState.RoundOver or MatchState.P1Wins or MatchState.P2Wins)
        {
            TotalGameTime += dt;
            _accumulator = Math.Min(_accumulator + dt, 0.1f);

            while (_accumulator >= FixedDeltaTime)
            {
                if (Combat.CurrentState == MatchState.Running)
                {
                    ushort p2Flags = UdpRelayClient.LatestOpponentFlags;

                    P1Input.ProcessNetworkInput(Player1!, (InputFlags)p1Flags, Camera!.Position, TotalGameTime);
                    P2Input.ProcessNetworkInput(Player2!, (InputFlags)p2Flags, Camera!.Position, TotalGameTime);
                }

                Combat.ProcessFixedUpdate(Player1!, Player2!, FixedDeltaTime);
                _accumulator -= FixedDeltaTime;
            }
        }

        UdpRelayClient.SendSnapshot(new UdpHostSnapshot
        {
            RoomCode = _roomState.RoomCode,
            SenderUsername = NetworkClient.CurrentUsername,
            Tick = _currentTick,

            MatchState = (byte)Combat.CurrentState,
            CountdownTimer = Combat.CountdownTimer,
            MatchTimer = Combat.MatchTimer,
            CurrentRound = (byte)Combat.CurrentRound,
            P1RoundsWon = (byte)Combat.P1RoundsWon,
            P2RoundsWon = (byte)Combat.P2RoundsWon,

            P1Health = Combat.P1Health,
            P1Pos = Player1!.Position,
            P1RotY = Player1.Rotation.Y,
            P1State = (byte)Player1.CurrentState,
            P1AttackType = (byte)Player1.CurrentAttackType,

            P2Health = Combat.P2Health,
            P2Pos = Player2!.Position,
            P2RotY = Player2.Rotation.Y,
            P2State = (byte)Player2.CurrentState,
            P2AttackType = (byte)Player2.CurrentAttackType
        });
    }

    private void UpdateAsClient(float dt, ushort localFlags)
    {
        UdpRelayClient.SendInput(_roomState.RoomCode, NetworkClient.CurrentUsername, _currentTick, localFlags);

        var snap = UdpRelayClient.LatestSnapshot;
        if (snap != null && snap.Value.Tick >= _lastAppliedSnapshotTick)
        {
            _lastAppliedSnapshotTick = snap.Value.Tick;
            var s = snap.Value;

            Combat.ApplyNetworkSnapshot(
                (MatchState)s.MatchState,
                s.CountdownTimer,
                s.MatchTimer,
                s.CurrentRound,
                s.P1RoundsWon,
                s.P2RoundsWon,
                s.P1Health,
                s.P2Health
            );

            ApplyRemotePlayerState(
                Player1!,
                s.P1Pos,
                s.P1RotY,
                (PlayerState)s.P1State,
                (AttackType)s.P1AttackType,
                ref _p1PrevRemoteState,
                ref _p1PrevAttackType,
                dt
            );

            ApplyRemotePlayerState(
                Player2!,
                s.P2Pos,
                s.P2RotY,
                (PlayerState)s.P2State,
                (AttackType)s.P2AttackType,
                ref _p2PrevRemoteState,
                ref _p2PrevAttackType,
                dt
            );
        }

        Player1!.SetOpponentPosition(Player2!.Position);
        Player2!.SetOpponentPosition(Player1!.Position);

        _accumulator = Math.Min(_accumulator + dt, 0.1f);
        while (_accumulator >= FixedDeltaTime)
        {
            Player1.UpdateAnimations(FixedDeltaTime);
            Player2.UpdateAnimations(FixedDeltaTime);
            _accumulator -= FixedDeltaTime;
        }
    }

    private static void ApplyRemotePlayerState(
        Player player,
        Vector3 targetPos,
        float targetRotY,
        PlayerState newState,
        AttackType newAttackType,
        ref PlayerState prevState,
        ref AttackType prevAttackType,
        float dt)
    {
        if (Vector3.DistanceSquared(player.Position, targetPos) > 4.0f)
        {
            player.Position = targetPos;
        }
        else
        {
            float lerpFactor = Math.Clamp(dt * 25f, 0f, 1f);
            player.Position = Vector3.Lerp(player.Position, targetPos, lerpFactor);
        }

        player.Rotation = new Vector3(0, targetRotY, 0);

        bool stateChanged = prevState != newState;
        bool attackChanged = newState == PlayerState.Attacking && newAttackType != AttackType.None && prevAttackType != newAttackType;

        if (stateChanged || attackChanged)
        {
            if (newState == PlayerState.Attacking)
            {
                if (newAttackType == AttackType.RP1 || newAttackType == AttackType.RP2)
                    player.AttackRP1();
                else
                    player.AttackLP1();
            }
            else
            {
                player.CurrentState = newState;
            }

            prevState = newState;
            prevAttackType = newAttackType;
        }
    }

    private InputFlags ReadKeyboardInputFlags()
    {
        if (Keyboard == null) return InputFlags.None;

        InputFlags flags = InputFlags.None;
        if (Keyboard.IsKeyPressed(Key.D) || Keyboard.IsKeyPressed(Key.Right)) flags |= InputFlags.Forward;
        if (Keyboard.IsKeyPressed(Key.A) || Keyboard.IsKeyPressed(Key.Left)) flags |= InputFlags.Backward;
        if (Keyboard.IsKeyPressed(Key.W) || Keyboard.IsKeyPressed(Key.Up)) flags |= InputFlags.Up;
        if (Keyboard.IsKeyPressed(Key.S) || Keyboard.IsKeyPressed(Key.Down)) flags |= InputFlags.Down;
        if (Keyboard.IsKeyPressed(Key.F) || Keyboard.IsKeyPressed(Key.Z)) flags |= InputFlags.Punch;
        if (Keyboard.IsKeyPressed(Key.G) || Keyboard.IsKeyPressed(Key.X)) flags |= InputFlags.RightPunch;

        return flags;
    }

    private void HandleRoomStateUpdate(RoomStateDTO roomState)
    {
        if (_isTransitioningOut) return;

        _roomState = roomState;
        if (!roomState.IsInMatch)
        {
            _pendingReturnToRoom = true;
        }
    }

    public override void OnRender(double deltaTime)
    {
        if (_isTransitioningOut) return;

        Gl.ClearColor(Color.FromArgb(255, 25, 30, 45));
        Gl.Clear((uint)(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit));

        DrawScene();
        RenderHud(isOnline: true);
    }

    public override void OnUnload()
    {
        UdpRelayClient.Stop();
        NetworkClient.OnRoomStateReceived -= HandleRoomStateUpdate;
        base.OnUnload();
    }
}