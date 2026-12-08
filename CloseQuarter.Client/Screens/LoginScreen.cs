using ImGuiNET;
using System.Numerics;
using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using System.Drawing;

using CloseQuarter.Client.Networking;
using CloseQuarter.Shared.DTOs;
using CloseQuarter.Client.Managers;

namespace CloseQuarter.Client.Screens;

public class LoginScreen : Screen
{
    private string _usernameInput = "";
    private string _passwordInput = "";
    private bool _rememberMe = false;
    private string _statusMessage = "";
    private bool _isProcessing = false;
    private bool _shouldNavigateToMenu = false;

    public override void OnLoad(GL gl, IWindow window)
    {
        base.OnLoad(gl, window);

        NetworkClient.OnAuthResponseReceived += HandleAuthResponse;
        NetworkClient.OnErrorMessageReceived += HandleErrorMessage;

        _ = TryAutoConnectAsync();
    }

    public override void OnUpdate(double deltaTime)
    {
        if (_shouldNavigateToMenu)
        {
            _shouldNavigateToMenu = false;
            ScreenManager.ChangeScreen(new OnlineMenuScreen());
        }
    }

    private async Task TryAutoConnectAsync()
    {
        _statusMessage = "Connecting to server...";
        bool connected = await NetworkClient.ConnectAsync("127.0.0.1", 5000);
        if (connected)
        {
            _statusMessage = "";
        }
        else
        {
            _statusMessage = "Server unreachable.";
        }
    }

    private void HandleAuthResponse(AuthResponseDTO response)
    {
        _isProcessing = false;
        if (response.Success)
        {
            NetworkClient.CurrentUsername = _usernameInput;
            _shouldNavigateToMenu = true;
        }
        else
        {
            _statusMessage = response.Message;
        }
    }

    private void HandleErrorMessage(string message)
    {
        _isProcessing = false;
        _statusMessage = message;
    }

    public override void OnRender(double deltaTime)
    {
        Gl.ClearColor(Color.FromArgb(255, 20, 22, 30));
        Gl.Clear((uint)ClearBufferMask.ColorBufferBit);

        DrawLoginUI();
    }

    private void DrawLoginUI()
    {
        float windowWidth = Window.Size.X;
        float windowHeight = Window.Size.Y;

        Vector2 size = new Vector2(400, 320);
        Vector2 pos = new Vector2((windowWidth - size.X) / 2f, (windowHeight - size.Y) / 2f);

        ImGui.SetNextWindowPos(pos);
        ImGui.SetNextWindowSize(size);
        ImGui.Begin("ONLINE MODE", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize);

        ImGui.SetWindowFontScale(1.4f);
        string title = "ONLINE MODE";
        ImGui.SetCursorPosX((ImGui.GetWindowWidth() - ImGui.CalcTextSize(title).X) / 2f);
        ImGui.TextColored(new Vector4(0.2f, 0.8f, 1.0f, 1.0f), title);
        ImGui.SetWindowFontScale(1.0f);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        ImGui.InputText("Username", ref _usernameInput, 32);
        ImGui.InputText("Password", ref _passwordInput, 32, ImGuiInputTextFlags.Password);

        ImGui.Checkbox("Remember Me", ref _rememberMe);
        ImGui.Spacing();

        if (!string.IsNullOrEmpty(_statusMessage))
        {
            ImGui.TextColored(new Vector4(1f, 0.8f, 0.2f, 1f), _statusMessage);
            ImGui.Spacing();
        }

        if (_isProcessing)
        {
            ImGui.Text("Processing...");
        }
        else
        {
            if (ImGui.Button("Login / Register", new Vector2(380, 40)))
            {
                if (!string.IsNullOrWhiteSpace(_usernameInput) && !string.IsNullOrWhiteSpace(_passwordInput))
                {
                    _isProcessing = true;
                    _statusMessage = "Connecting...";
                    _ = NetworkClient.SendPacketAsync(PacketType.LoginRequest, new LoginRequestDTO
                    {
                        Username = _usernameInput,
                        Password = _passwordInput,
                        RememberMe = _rememberMe
                    });
                }
            }

            ImGui.Spacing();

            if (ImGui.Button("Back to Main Menu", new Vector2(380, 40)))
            {
                ScreenManager.ChangeScreen(new MainMenuScreen());
            }
        }

        ImGui.End();
    }

    public override void OnUnload()
    {
        NetworkClient.OnAuthResponseReceived -= HandleAuthResponse;
        NetworkClient.OnErrorMessageReceived -= HandleErrorMessage;
    }
}