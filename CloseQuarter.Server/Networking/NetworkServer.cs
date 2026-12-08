using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using CloseQuarter.Server.Data;
using CloseQuarter.Server.Rooms;
using CloseQuarter.Shared.DTOs;
using CloseQuarter.Server.Services;

namespace CloseQuarter.Server.Networking;

public class NetworkServer
{
    private readonly TcpListener _tcpListener;
    private readonly RoomManager _roomManager = new();
    private readonly UdpRelayServer _udpRelayServer;
    private bool _isRunning = false;

    public NetworkServer(int tcpPort = 5000, int udpPort = 5001)
    {
        _tcpListener = new TcpListener(IPAddress.Any, tcpPort);
        _udpRelayServer = new UdpRelayServer(udpPort);
    }

    public void Start()
    {
        _isRunning = true;
        _tcpListener.Start();
        _udpRelayServer.Start();
        Console.WriteLine("[Server] TCP and UDP listeners started.");
        Task.Run(AcceptClientsAsync);
    }

    private async Task AcceptClientsAsync()
    {
        while (_isRunning)
        {
            try
            {
                var clientSocket = await _tcpListener.AcceptTcpClientAsync();
                _ = Task.Run(() => HandleClientAsync(clientSocket));
            }
            catch (Exception ex)
            {
                if (!_isRunning) break;
                Console.WriteLine($"[Server] Error accepting client: {ex.Message}");
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client)
    {
        var stream = client.GetStream();
        byte[] lengthBuffer = new byte[4];
        string? loggedUsername = null;

        while (_isRunning && client.Connected)
        {
            try
            {
                int read = await stream.ReadAsync(lengthBuffer, 0, 4);
                if (read < 4) break;

                int packetLength = BitConverter.ToInt32(lengthBuffer, 0);
                byte[] packetData = new byte[packetLength];

                int totalBytesRead = 0;
                while (totalBytesRead < packetLength)
                {
                    int chunk = await stream.ReadAsync(packetData, totalBytesRead, packetLength - totalBytesRead);
                    if (chunk == 0) break;
                    totalBytesRead += chunk;
                }

                byte packetType = packetData[0];
                string jsonPayload = Encoding.UTF8.GetString(packetData, 1, packetLength - 1);

                loggedUsername = await ProcessPacketAsync(client, (PacketType)packetType, jsonPayload, loggedUsername);
            }
            catch
            {
                break;
            }
        }

        if (!string.IsNullOrEmpty(loggedUsername))
        {
            var leftRoom = _roomManager.RemovePlayerFromAll(loggedUsername);
            if (leftRoom != null)
            {
                await BroadcastRoomStateAsync(leftRoom);
            }
        }

        client.Close();
    }

    private async Task<string?> ProcessPacketAsync(TcpClient client, PacketType type, string json, string? currentUsername)
{
    using var db = new AppDbContext();
    var authService = new AuthService(db);

    switch (type)
    {
        case PacketType.LoginRequest:
        case PacketType.RegisterRequest:
            var loginDto = JsonSerializer.Deserialize<LoginRequestDTO>(json);
            if (loginDto != null)
            {
                var authResponse = await authService.LoginOrRegisterAsync(loginDto);
                await SendPacketAsync(client, PacketType.LoginResponse, authResponse);

                if (authResponse.Success)
                {
                    return authResponse.Username;
                }
            }
            return currentUsername;

        case PacketType.TokenLoginRequest:
            var tokenDto = JsonSerializer.Deserialize<TokenLoginRequestDTO>(json);
            if (tokenDto != null)
            {
                var authResponse = await authService.LoginWithTokenAsync(tokenDto);
                await SendPacketAsync(client, PacketType.LoginResponse, authResponse);

                if (authResponse.Success)
                {
                    return authResponse.Username;
                }
            }
            return currentUsername;

        case PacketType.MatchmakeRequest:
            var matchDto = JsonSerializer.Deserialize<MatchmakeRequestDTO>(json);
            string mmUser = matchDto?.Username ?? currentUsername ?? "Player";
            var mmRoom = _roomManager.FindMatchmakingRoom(mmUser, client);
            if (mmRoom != null)
            {
                await BroadcastRoomStateAsync(mmRoom);
            }
            break;

        case PacketType.CreateRoomRequest:
            var createDto = JsonSerializer.Deserialize<CreateRoomRequestDTO>(json);
            if (createDto != null)
            {
                string uName = string.IsNullOrEmpty(createDto.Username) ? (currentUsername ?? "Player1") : createDto.Username;
                var room = _roomManager.CreateRoom(createDto.Type, uName, client);
                await BroadcastRoomStateAsync(room);
            }
            break;

        case PacketType.JoinRoomRequest:
            var joinDto = JsonSerializer.Deserialize<JoinRoomRequestDTO>(json);
            if (joinDto != null)
            {
                string uName = string.IsNullOrEmpty(joinDto.Username) ? (currentUsername ?? "Player2") : joinDto.Username;
                var room = _roomManager.JoinRoom(joinDto.RoomCode, uName, client);
                if (room != null)
                {
                    await BroadcastRoomStateAsync(room);
                }
                else
                {
                    await SendPacketAsync(client, PacketType.ErrorMessage, "The room is full or does not exist.");
                }
            }
            break;

        case PacketType.SelectCharacterRequest:
            var selectDto = JsonSerializer.Deserialize<SelectCharacterRequestDTO>(json);
            if (selectDto != null)
            {
                var room = _roomManager.HandleSelectCharacter(selectDto);
                if (room != null)
                {
                    await BroadcastRoomStateAsync(room);
                }
            }
            break;

        case PacketType.SetReadyRequest:
            var readyDto = JsonSerializer.Deserialize<SetReadyRequestDTO>(json);
            if (readyDto != null)
            {
                var room = _roomManager.HandleSetReady(readyDto);
                if (room != null)
                {
                    await BroadcastRoomStateAsync(room);
                }
            }
            break;
    }

    return currentUsername;
}

    private async Task SendPacketAsync<T>(TcpClient client, PacketType type, T payload)
    {
        if (!client.Connected) return;

        try
        {
            byte[] body = JsonSerializer.SerializeToUtf8Bytes(payload);
            byte[] packet = new byte[1 + body.Length];
            packet[0] = (byte)type;
            Array.Copy(body, 0, packet, 1, body.Length);

            byte[] length = BitConverter.GetBytes(packet.Length);

            var stream = client.GetStream();
            await stream.WriteAsync(length, 0, 4);
            await stream.WriteAsync(packet, 0, packet.Length);
        }
        catch { }
    }

    private async Task BroadcastRoomStateAsync(Room room)
    {
        var dto = room.ToDTO();
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(dto);

        byte[] packet = new byte[1 + payload.Length];
        packet[0] = (byte)PacketType.RoomStateResponse;
        Array.Copy(payload, 0, packet, 1, payload.Length);

        byte[] lengthPrefix = BitConverter.GetBytes(packet.Length);

        async Task SendTo(TcpClient? sock)
        {
            if (sock != null && sock.Connected)
            {
                try
                {
                    var stream = sock.GetStream();
                    await stream.WriteAsync(lengthPrefix, 0, 4);
                    await stream.WriteAsync(packet, 0, packet.Length);
                }
                catch { }
            }
        }

        await SendTo(room.Player1?.ClientSocket);
        await SendTo(room.Player2?.ClientSocket);
    }

    public void Stop()
    {
        _isRunning = false;
        try
        {
            _tcpListener.Stop();
        }
        catch { }

        _udpRelayServer.Stop();
        Console.WriteLine("[Server] Stopped TCP & UDP services.");
    }

}