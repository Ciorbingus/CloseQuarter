namespace CloseQuarter.Shared.DTOs;

public enum PacketType : byte
{
    ErrorMessage = 0,

    RegisterRequest = 1,
    RegisterResponse = 2,
    LoginRequest = 3,
    LoginResponse = 4,
    TokenLoginRequest = 5,

    CreateRoomRequest = 10,
    JoinRoomRequest = 11,
    LeaveRoomRequest = 12,
    SelectCharacterRequest = 13,
    SetReadyRequest = 14,
    RoomStateResponse = 15,
    MatchmakeRequest = 16,

    PlayerInput = 20,
    GameStateSnapshot = 21
}

public class NetworkPacket
{
    public PacketType Type { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
}