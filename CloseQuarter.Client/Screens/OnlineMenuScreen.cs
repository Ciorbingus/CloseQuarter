using ImGuiNET;
using System.Numerics;

using CloseQuarter.Client.Networking;
using CloseQuarter.Client.Managers;
using CloseQuarter.Shared.DTOs;

namespace CloseQuarter.Client.Screens;

public class OnlineMenuScreen : Screen
{
    private string _joinCodeInput = "";
    private string _statusMessage = "";
    private Vector4 _statusColor = new Vector4(1, 1, 1, 1);
    private bool _isProcessing = false;
    private bool _showJoinModal = false;

    public override void OnLoad(Silk.NET.OpenGL.GL gl, Silk.NET.Windowing.IWindow window)
    {
        base.OnLoad(gl, window);

        NetworkClient.OnRoomStateReceived += HandleRoomStateReceived;
        NetworkClient.OnErrorMessageReceived += HandleErrorMessage;
    }

    public override void OnRender(double deltaTime)
    {
        Gl.ClearColor(System.Drawing.Color.FromArgb(255, 20, 22, 30));
        Gl.Clear((uint)Silk.NET.OpenGL.ClearBufferMask.ColorBufferBit);

        DrawLobbyMenuUI();

        if (_showJoinModal)
        {
            DrawJoinRoomModal();
        }
    }

    public override void OnUpdate(double deltaTime)
    {

    }

    private void DrawLobbyMenuUI()
    {
        float windowWidth = Window.Size.X;
        float windowHeight = Window.Size.Y;

        Vector2 size = new Vector2(400, 380);
        Vector2 pos = new Vector2((windowWidth - size.X) / 2f, (windowHeight - size.Y) / 2f);

        ImGui.SetNextWindowPos(pos);
        ImGui.SetNextWindowSize(size);
        ImGui.Begin("ONLINE LOBBY", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize);

        ImGui.SetWindowFontScale(1.8f);
        string title = "ONLINE MODE";
        ImGui.SetCursorPosX((ImGui.GetWindowWidth() - ImGui.CalcTextSize(title).X) / 2f);
        ImGui.TextColored(new Vector4(0.2f, 0.8f, 1.0f, 1.0f), title);
        ImGui.SetWindowFontScale(1.0f);

        ImGui.SetCursorPosX((ImGui.GetWindowWidth() - ImGui.CalcTextSize($"Logged in as: {NetworkClient.CurrentUsername}").X) / 2f);
        ImGui.TextColored(new Vector4(1.0f, 0.8f, 0.2f, 1.0f), $"Logged in as: {NetworkClient.CurrentUsername}");

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        if (_isProcessing)
        {
            ImGui.TextColored(new Vector4(1, 0.8f, 0.2f, 1), _statusMessage);
            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0.8f, 0.2f, 0.2f, 1.0f));
            if (ImGui.Button("Cancel Search / Back", new Vector2(380, 45)))
            {
                CancelSearch();
            }
            ImGui.PopStyleColor();
        }
        else
        {
            if (ImGui.Button("Search Opponent (Matchmaking)", new Vector2(380, 45)))
            {
                _isProcessing = true;
                _statusMessage = "Searching for players...";
                _statusColor = new Vector4(0.2f, 0.8f, 1.0f, 1.0f);

                _ = NetworkClient.SendPacketAsync(PacketType.MatchmakeRequest, new { Username = NetworkClient.CurrentUsername });
            }

            if (ImGui.Button("Make Private Room", new Vector2(380, 45)))
            {
                _isProcessing = true;
                _statusMessage = "Creating private room...";
                _statusColor = new Vector4(0.2f, 0.8f, 1.0f, 1.0f);

                _ = NetworkClient.SendPacketAsync(PacketType.CreateRoomRequest, new
                {
                    Type = RoomType.Private,
                    Username = NetworkClient.CurrentUsername
                });
            }

            if (ImGui.Button("Join Private Room", new Vector2(380, 45)))
            {
                _showJoinModal = true;
            }

            ImGui.Spacing();
            ImGui.Separator();
            ImGui.Spacing();

            if (ImGui.Button("Logout / Disconnect", new Vector2(380, 40)))
            {
                NetworkClient.Disconnect();
                ScreenManager.ChangeScreen(new LoginScreen());
            }
        }

        if (!_isProcessing && !string.IsNullOrEmpty(_statusMessage))
        {
            ImGui.Spacing();
            ImGui.TextColored(_statusColor, _statusMessage);
        }

        ImGui.End();
    }

    private void CancelSearch()
    {
        _isProcessing = false;
        _statusMessage = "Search cancelled.";
        _statusColor = new Vector4(1.0f, 0.5f, 0.2f, 1.0f);

        _ = NetworkClient.SendPacketAsync(PacketType.LeaveRoomRequest, new
        {
            Username = NetworkClient.CurrentUsername
        });
    }

    private void DrawJoinRoomModal()
    {
        float windowWidth = Window.Size.X;
        float windowHeight = Window.Size.Y;

        Vector2 size = new Vector2(320, 180);
        Vector2 pos = new Vector2((windowWidth - size.X) / 2f, (windowHeight - size.Y) / 2f);

        ImGui.SetNextWindowPos(pos);
        ImGui.SetNextWindowSize(size);
        ImGui.Begin("Enter Room Code", ref _showJoinModal, ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoResize);

        ImGui.Text("Enter 6-character room code:");
        ImGui.InputText("##CodeInput", ref _joinCodeInput, 6);

        ImGui.Spacing();

        if (ImGui.Button("Join Room", new Vector2(140, 35)))
        {
            if (_joinCodeInput.Trim().Length == 6)
            {
                _isProcessing = true;
                _showJoinModal = false;
                _statusMessage = "Joining room...";
                _statusColor = new Vector4(0.2f, 0.8f, 1.0f, 1.0f);

                _ = NetworkClient.SendPacketAsync(PacketType.JoinRoomRequest, new JoinRoomRequestDTO
                {
                    RoomCode = _joinCodeInput.Trim().ToUpper()
                });
            }
            else
            {
                _statusMessage = "Code must be 6 characters!";
                _statusColor = new Vector4(1.0f, 0.3f, 0.3f, 1.0f);
            }
        }

        ImGui.SameLine();

        if (ImGui.Button("Cancel", new Vector2(140, 35)))
        {
            _showJoinModal = false;
        }

        ImGui.End();
    }

    private void HandleRoomStateReceived(RoomStateDTO roomState)
    {
        _isProcessing = false;
        ScreenManager.ChangeScreen(new OnlineRoomScreen(roomState));
    }

    private void HandleErrorMessage(string error)
    {
        _isProcessing = false;
        _statusMessage = error;
        _statusColor = new Vector4(1.0f, 0.3f, 0.3f, 1.0f);
    }

    public override void OnUnload()
    {
        NetworkClient.OnRoomStateReceived -= HandleRoomStateReceived;
        NetworkClient.OnErrorMessageReceived -= HandleErrorMessage;
    }
}