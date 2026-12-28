using ImGuiNET;
using System.Numerics;
using CloseQuarter.Client.Managers;
using CloseQuarter.Client.Models;
using CloseQuarter.Client.MapComponents;

namespace CloseQuarter.Client.Graphics;

public class MatchHudUI
{
    private Vector4 _timerColor = new(1.0f, 1.0f, 1.0f, 1.0f);

    public void Render(
        CombatManager combat,
        string p1Name,
        string p2Name,
        PlayerState p1State,
        PlayerState p2State,
        int windowWidth,
        int windowHeight,
        bool isOnline = false,
        bool showInteractiveWinnerMenu = false,
        Action? onResume = null,
        Action? onRestart = null,
        Action? onQuit = null)
    {
        DrawTopHUD(combat, p1Name, p2Name, windowWidth);

        switch (combat.CurrentState)
        {
            case MatchState.Starting:
                DrawCountdownOverlay(combat, windowWidth, windowHeight);
                break;

            case MatchState.Paused:
                if (!isOnline)
                {
                    DrawPauseMenuUI(windowWidth, windowHeight, onResume, onRestart, onQuit);
                }
                break;

            case MatchState.RoundOver:
                DrawVictoryOverlay(combat, p1Name, p2Name, p1State, p2State, windowWidth, windowHeight);
                break;

            case MatchState.P1Wins:
            case MatchState.P2Wins:
                if (showInteractiveWinnerMenu)
                {
                    DrawInteractiveWinnerUI(combat, p1Name, p2Name, windowWidth, windowHeight, onRestart, onQuit);
                }
                else
                {
                    DrawVictoryOverlay(combat, p1Name, p2Name, p1State, p2State, windowWidth, windowHeight);
                }
                break;
        }
    }

    private void DrawTopHUD(CombatManager combat, string p1Name, string p2Name, float windowWidth)
    {
        // --- PLAYER 1 HUD ---
        ImGui.SetNextWindowPos(new Vector2(20, 20));
        ImGui.SetNextWindowSize(new Vector2(400, 90));
        ImGui.Begin("P1_HUD", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs);

        ImGui.TextColored(new Vector4(0.2f, 0.8f, 1.0f, 1.0f), p1Name.ToUpper());
        PushHealthBarStyle(combat.P1Health);
        ImGui.ProgressBar(combat.P1Health / CombatManager.MaxHealth, new Vector2(350, 22), $"{combat.P1Health:F0} HP");
        ImGui.PopStyleColor();

        string p1Rounds = BuildRoundsString(combat.P1RoundsWon);
        ImGui.TextColored(new Vector4(1f, 0.8f, 0.2f, 1f), $"Rounds: {p1Rounds}");
        ImGui.End();

        // --- TIMER HUD ---
        ImGui.SetNextWindowPos(new Vector2((windowWidth / 2f) - 40, 15));
        ImGui.SetNextWindowSize(new Vector2(80, 60));
        ImGui.Begin("Timer_HUD", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs);

        ImGui.SetWindowFontScale(1.8f);
        UpdateTimerColor(combat.MatchTimer);
        ImGui.TextColored(_timerColor, $"{combat.MatchTimer:F0}");
        ImGui.SetWindowFontScale(1.0f);
        ImGui.End();

        // --- PLAYER 2 HUD ---
        ImGui.SetNextWindowPos(new Vector2(windowWidth - 420, 20));
        ImGui.SetNextWindowSize(new Vector2(400, 90));
        ImGui.Begin("P2_HUD", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs);

        string p2Upper = p2Name.ToUpper();
        float posX = ImGui.GetWindowWidth() - ImGui.CalcTextSize(p2Upper).X - 50;
        ImGui.SetCursorPosX(posX);
        ImGui.TextColored(new Vector4(1.0f, 0.3f, 0.3f, 1.0f), p2Upper);

        PushHealthBarStyle(combat.P2Health);
        ImGui.SetCursorPosX(ImGui.GetWindowWidth() - 350 - 50);
        ImGui.ProgressBar(combat.P2Health / CombatManager.MaxHealth, new Vector2(350, 22), $"{combat.P2Health:F0} HP");
        ImGui.PopStyleColor();

        string p2Rounds = BuildRoundsString(combat.P2RoundsWon);
        ImGui.SetCursorPosX(ImGui.GetWindowWidth() - ImGui.CalcTextSize($"Rounds: {p2Rounds}").X - 50);
        ImGui.TextColored(new Vector4(1f, 0.8f, 0.2f, 1f), $"Rounds: {p2Rounds}");
        ImGui.End();
    }

    private void DrawCountdownOverlay(CombatManager combat, float windowWidth, float windowHeight)
    {
        ImGui.SetNextWindowPos(new Vector2(0, windowHeight * 0.35f));
        ImGui.SetNextWindowSize(new Vector2(windowWidth, 200));
        ImGui.Begin("Countdown", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs);

        ImGui.SetWindowFontScale(4.0f);

        string text;
        Vector4 color;

        float timer = combat.CountdownTimer;
        if (timer > 3.0f) { text = $"ROUND {combat.CurrentRound}"; color = new Vector4(1, 0.8f, 0.2f, 1); }
        else if (timer > 2.0f) { text = "READY"; color = new Vector4(1, 0.5f, 0.2f, 1); }
        else if (timer > 1.0f) { text = "SET"; color = new Vector4(0.2f, 1f, 0.2f, 1); }
        else { text = "FIGHT!"; color = new Vector4(0.2f, 0.8f, 1f, 1); }

        float textX = (windowWidth - ImGui.CalcTextSize(text).X) / 2f;
        ImGui.SetCursorPosX(textX);
        ImGui.TextColored(color, text);

        ImGui.End();
    }

    private void DrawVictoryOverlay(
        CombatManager combat,
        string p1Name,
        string p2Name,
        PlayerState p1State,
        PlayerState p2State,
        float windowWidth,
        float windowHeight)
    {
        ImGui.SetNextWindowPos(new Vector2(0, windowHeight * 0.40f));
        ImGui.SetNextWindowSize(new Vector2(windowWidth, 180));
        ImGui.Begin("VictoryOverlay", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoInputs);

        ImGui.SetWindowFontScale(3.5f);

        string winnerName = p1State == PlayerState.Victory ? p1Name.ToUpper() :
                           (p2State == PlayerState.Victory ? p2Name.ToUpper() : "PLAYER");

        bool isFinalMatch = combat.CurrentState == MatchState.P1Wins || combat.CurrentState == MatchState.P2Wins;
        string text = isFinalMatch ? $"{winnerName} WINS THE MATCH!" : $"{winnerName} WINS THE ROUND!";

        Vector4 color = p1State == PlayerState.Victory
            ? new Vector4(0.2f, 0.8f, 1.0f, 1.0f)
            : new Vector4(1.0f, 0.3f, 0.3f, 1.0f);

        float textX = (windowWidth - ImGui.CalcTextSize(text).X) / 2f;
        ImGui.SetCursorPosX(textX);
        ImGui.TextColored(color, text);

        ImGui.End();
    }

    private void DrawInteractiveWinnerUI(
        CombatManager combat,
        string p1Name,
        string p2Name,
        float windowWidth,
        float windowHeight,
        Action? onRestart,
        Action? onQuit)
    {
        Vector2 gameOverSize = new(400, 220);
        Vector2 gameOverPos = new((windowWidth - gameOverSize.X) / 2f, (windowHeight - gameOverSize.Y) / 2f);

        ImGui.SetNextWindowPos(gameOverPos);
        ImGui.SetNextWindowSize(gameOverSize);
        ImGui.Begin("WinnerWindow", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize);

        ImGui.SetWindowFontScale(2.0f);

        string winnerText = combat.CurrentState == MatchState.P1Wins
            ? $"{p1Name.ToUpper()} WINS MATCH!"
            : $"{p2Name.ToUpper()} WINS MATCH!";

        Vector4 winnerColor = combat.CurrentState == MatchState.P1Wins
            ? new Vector4(0.2f, 0.8f, 1.0f, 1.0f)
            : new Vector4(1.0f, 0.3f, 0.3f, 1.0f);

        float titleX = (ImGui.GetWindowWidth() - ImGui.CalcTextSize(winnerText).X) / 2f;
        ImGui.SetCursorPosX(titleX);
        ImGui.TextColored(winnerColor, winnerText);
        ImGui.SetWindowFontScale(1.0f);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        if (ImGui.Button("Restart Game", new Vector2(380, 40))) onRestart?.Invoke();
        if (ImGui.Button("Return to Main Menu", new Vector2(380, 40))) onQuit?.Invoke();

        ImGui.End();
    }

    private void DrawPauseMenuUI(
        float windowWidth,
        float windowHeight,
        Action? onResume,
        Action? onRestart,
        Action? onQuit)
    {
        Vector2 size = new(300, 220);
        Vector2 pos = new((windowWidth - size.X) / 2f, (windowHeight - size.Y) / 2f);

        ImGui.SetNextWindowPos(pos);
        ImGui.SetNextWindowSize(size);
        ImGui.Begin("PAUSED", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize);

        ImGui.SetWindowFontScale(1.8f);
        string title = "PAUSED";
        ImGui.SetCursorPosX((ImGui.GetWindowWidth() - ImGui.CalcTextSize(title).X) / 2f);
        ImGui.TextColored(new Vector4(1f, 0.9f, 0.2f, 1f), title);
        ImGui.SetWindowFontScale(1.0f);

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.Spacing();

        if (ImGui.Button("Resume", new Vector2(280, 40))) onResume?.Invoke();
        if (ImGui.Button("Restart Match", new Vector2(280, 40))) onRestart?.Invoke();
        if (ImGui.Button("Quit to Menu", new Vector2(280, 40))) onQuit?.Invoke();

        ImGui.End();
    }

    private static string BuildRoundsString(int roundsWon)
    {
        string result = "";
        for (int i = 0; i < CombatManager.RoundsToWin; i++)
        {
            result += (i < roundsWon) ? " [X] " : " [ ] ";
        }
        return result;
    }

    private static void PushHealthBarStyle(float health)
    {
        if (health < 25f) ImGui.PushStyleColor(ImGuiCol.PlotHistogram, new Vector4(0.9f, 0.1f, 0.1f, 1.0f));
        else if (health < 50f) ImGui.PushStyleColor(ImGuiCol.PlotHistogram, new Vector4(0.9f, 0.6f, 0.2f, 1.0f));
        else if (health < 75f) ImGui.PushStyleColor(ImGuiCol.PlotHistogram, new Vector4(0.9f, 0.8f, 0.1f, 1.0f));
        else ImGui.PushStyleColor(ImGuiCol.PlotHistogram, new Vector4(0.1f, 0.8f, 0.2f, 1.0f));
    }

    private void UpdateTimerColor(float timer)
    {
        if (timer < 15f) _timerColor = new Vector4(1.0f, 0.2f, 0.2f, 1.0f);
        else if (timer < 45f) _timerColor = new Vector4(1.0f, 0.6f, 0.2f, 1.0f);
        else if (timer < 75f) _timerColor = new Vector4(1.0f, 0.9f, 0.2f, 1.0f);
        else _timerColor = new Vector4(1.0f, 1.0f, 1.0f, 1.0f);
    }
}