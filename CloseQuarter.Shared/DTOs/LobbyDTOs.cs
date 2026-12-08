namespace CloseQuarter.Shared.DTOs;

public class LoginRequestDTO
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; } = false;
}

public class AuthResponseDTO
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string? SessionToken { get; set; }
}

public class TokenLoginRequestDTO
{
    public string SessionToken { get; set; } = string.Empty;
}

public enum RoomType
{
    Matchmaking,
    Private
}

public class CreateRoomRequestDTO
{
    public RoomType Type { get; set; } = RoomType.Private;
    public string Username { get; set; } = string.Empty;
}

public class JoinRoomRequestDTO
{
    public string RoomCode { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
}

public class MatchmakeRequestDTO
{
    public string Username { get; set; } = string.Empty;
}

public class RoomPlayerStateDTO
{
    public string Username { get; set; } = string.Empty;
    public string SelectedCharacterId { get; set; } = "bobi";
    public bool IsReady { get; set; } = false;
    public int Score { get; set; } = 0;
}

public class RoomStateDTO
{
    public string RoomCode { get; set; } = string.Empty;
    public RoomType Type { get; set; }
    public RoomPlayerStateDTO? Player1 { get; set; }
    public RoomPlayerStateDTO? Player2 { get; set; }
    public string SelectedMapId { get; set; } = "test_map";
    public bool IsInMatch { get; set; } = false;
}

public class SelectCharacterRequestDTO
{
    public string RoomCode { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string CharacterId { get; set; } = string.Empty;
}

public class SetReadyRequestDTO
{
    public string RoomCode { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public bool IsReady { get; set; }
}

public class PlayerInputPacketDTO
{
    public string RoomCode { get; set; } = string.Empty;
    public string SenderUsername { get; set; } = string.Empty;
    public uint TickNumber { get; set; }
    public ushort InputFlags { get; set; }
}

public class PlayerNetStateDTO
{
    public float PositionX { get; set; }
    public float PositionY { get; set; }
    public float PositionZ { get; set; }
    public float RotationY { get; set; }
    public float Health { get; set; }
    public byte CurrentState { get; set; }
}

public class GameStateSnapshotDTO
{
    public string RoomCode { get; set; } = string.Empty;
    public uint TickNumber { get; set; }
    public byte MatchState { get; set; }
    public float MatchTimer { get; set; }
    public byte CountdownTimer { get; set; }
    public byte P1RoundsWon { get; set; }
    public byte P2RoundsWon { get; set; }

    public PlayerNetStateDTO Player1 { get; set; } = new();
    public PlayerNetStateDTO Player2 { get; set; } = new();
}