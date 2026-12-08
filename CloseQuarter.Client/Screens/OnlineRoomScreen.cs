using ImGuiNET;
using System.Numerics;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using System.Drawing;

using CloseQuarter.Client.Networking;
using CloseQuarter.Shared.DTOs;
using CloseQuarter.Client.Managers;

namespace CloseQuarter.Client.Screens;

public class OnlineRoomScreen : Screen
{
    private RoomStateDTO _roomState;
    private bool _isLocalReady = false;
    private string _selectedCharacter = "bobi";
    private bool _shouldStartMatch = false;

    private readonly string[] _availableCharacters = new[] { "bobi", "toma" };

    public OnlineRoomScreen(RoomStateDTO initialRoomState)
    {
        _roomState = initialRoomState;

        var localPlayer = GetLocalPlayerState();
        if (localPlayer != null)
        {
            _selectedCharacter = localPlayer.SelectedCharacterId;
            _isLocalReady = localPlayer.IsReady;
        }
    }

    public override void OnLoad(GL gl, IWindow window)
    {
        base.OnLoad(gl, window);

        NetworkClient.OnRoomStateReceived += HandleRoomStateUpdate;
    }

    private void HandleRoomStateUpdate(RoomStateDTO updatedState)
    {
        _roomState = updatedState;

        var localPlayer = GetLocalPlayerState();
        if (localPlayer != null)
        {
            _isLocalReady = localPlayer.IsReady;
        }

        if (_roomState.IsInMatch || 
           (_roomState.Player1 != null && _roomState.Player2 != null &&
            _roomState.Player1.IsReady && _roomState.Player2.IsReady))
        {
            _shouldStartMatch = true;
        }
    }

    public override void OnUpdate(double deltaTime)
    {
        if (_shouldStartMatch)
        {
            _shouldStartMatch = false;
            ScreenManager.ChangeScreen(new OnlineMatchScreen(_roomState));
        }
    }

    private RoomPlayerStateDTO? GetLocalPlayerState()
    {
        if (_roomState.Player1?.Username == NetworkClient.CurrentUsername) return _roomState.Player1;
        if (_roomState.Player2?.Username == NetworkClient.CurrentUsername) return _roomState.Player2;
        return null;
    }

    public override void OnRender(double deltaTime)
    {
        Gl.ClearColor(Color.FromArgb(255, 20, 22, 30));
        Gl.Clear((uint)ClearBufferMask.ColorBufferBit);

        DrawRoomUI();
    }

    private void DrawRoomUI()
    {
        float windowWidth = Window.Size.X;
        float windowHeight = Window.Size.Y;

        Vector2 size = new Vector2(600, 440);
        Vector2 pos = new Vector2((windowWidth - size.X) / 2f, (windowHeight - size.Y) / 2f);

        ImGui.SetNextWindowPos(pos);
        ImGui.SetNextWindowSize(size);
        ImGui.Begin("MATCH LOBBY", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize);

        ImGui.SetWindowFontScale(1.8f);
        string title = $"ROOM CODE: {_roomState.RoomCode}";
        ImGui.SetCursorPosX((ImGui.GetWindowWidth() - ImGui.CalcTextSize(title).X) / 2f);
        ImGui.TextColored(new Vector4(1.0f, 0.8f, 0.2f, 1.0f), title);
        ImGui.SetWindowFontScale(1.0f);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        ImGui.Columns(2, "PlayerColumns", true);

        DrawPlayerSlotUI(_roomState.Player1, "PLAYER 1 (HOST)", new Vector4(0.2f, 0.8f, 1.0f, 1.0f));

        ImGui.NextColumn();

        DrawPlayerSlotUI(_roomState.Player2, "PLAYER 2", new Vector4(1.0f, 0.3f, 0.3f, 1.0f));

        ImGui.Columns(1);
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        DrawLocalControlsUI();

        ImGui.End();
    }

    private void DrawPlayerSlotUI(RoomPlayerStateDTO? player, string slotTitle, Vector4 color)
    {
        ImGui.TextColored(color, slotTitle);
        ImGui.Separator();

        if (player != null)
        {
            ImGui.Text($"Username: {player.Username}");
            ImGui.Text($"Fighter: {player.SelectedCharacterId.ToUpper()}");

            if (player.IsReady)
                ImGui.TextColored(new Vector4(0.2f, 1.0f, 0.2f, 1.0f), "[ READY ]");
            else
                ImGui.TextColored(new Vector4(1.0f, 0.5f, 0.2f, 1.0f), "[ NOT READY ]");

            ImGui.Spacing();
            ImGui.TextColored(new Vector4(1.0f, 0.84f, 0.0f, 1.0f), $"Wins: {player.Score}");
        }
        else
        {
            ImGui.TextColored(new Vector4(0.5f, 0.5f, 0.5f, 1.0f), "Waiting for opponent...");
            ImGui.Spacing();
            ImGui.TextDisabled("Wins: 0");
        }
    }

    private void DrawLocalControlsUI()
    {
        ImGui.Text("Select Your Fighter:");

        foreach (var charId in _availableCharacters)
        {
            bool isSelected = _selectedCharacter == charId;
            if (isSelected) ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.2f, 0.6f, 0.9f, 1.0f));

            if (ImGui.Button(charId.ToUpper(), new Vector2(120, 35)))
            {
                if (!_isLocalReady)
                {
                    _selectedCharacter = charId;
                    _ = NetworkClient.SendPacketAsync(PacketType.SelectCharacterRequest, new SelectCharacterRequestDTO
                    {
                        RoomCode = _roomState.RoomCode,
                        Username = NetworkClient.CurrentUsername,
                        CharacterId = charId
                    });
                }
            }

            if (isSelected) ImGui.PopStyleColor();
            ImGui.SameLine();
        }

        ImGui.NewLine();
        ImGui.Spacing();

        string readyBtnText = _isLocalReady ? "CANCEL READY" : "READY!";
        Vector4 readyBtnColor = _isLocalReady ? new Vector4(0.8f, 0.2f, 0.2f, 1.0f) : new Vector4(0.2f, 0.8f, 0.2f, 1.0f);

        ImGui.PushStyleColor(ImGuiCol.Button, readyBtnColor);
        if (ImGui.Button(readyBtnText, new Vector2(260, 45)))
        {
            _isLocalReady = !_isLocalReady;
            _ = NetworkClient.SendPacketAsync(PacketType.SetReadyRequest, new SetReadyRequestDTO
            {
                RoomCode = _roomState.RoomCode,
                Username = NetworkClient.CurrentUsername,
                IsReady = _isLocalReady
            });
        }
        ImGui.PopStyleColor();

        ImGui.SameLine();

        if (ImGui.Button("Leave Room", new Vector2(260, 45)))
        {
            ScreenManager.ChangeScreen(new OnlineMenuScreen());
        }
    }

    public override void OnUnload()
    {
        NetworkClient.OnRoomStateReceived -= HandleRoomStateUpdate;
    }
}