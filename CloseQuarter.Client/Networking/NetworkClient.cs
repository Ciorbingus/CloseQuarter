using System.Net.Sockets;
using System.Text.Json;
using CloseQuarter.Shared.DTOs;
using CloseQuarter.Shared.Networking;

namespace CloseQuarter.Client.Networking;

public static class NetworkClient
{
    private static TcpClient? _client;
    private static NetworkStream? _stream;
    private static bool _isRunning = false;

    public static string ServerIp { get; private set; } = "127.0.0.1";
    public static string CurrentUsername { get; set; } = string.Empty;

    public static event Action<AuthResponseDTO>? OnAuthResponseReceived;
    public static event Action<string>? OnErrorMessageReceived;
    public static event Action<RoomStateDTO>? OnRoomStateReceived;

    public static async Task<bool> ConnectAsync(string ip, int port)
    {
        try
        {
            ServerIp = ip;
            _client = new TcpClient();
            await _client.ConnectAsync(ip, port);
            _stream = _client.GetStream();
            _isRunning = true;

            _ = Task.Run(ReceiveLoopAsync);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static async Task SendPacketAsync<T>(PacketType type, T payload)
    {
        if (_stream == null || !_isRunning) return;

        try
        {
            byte[] body = JsonSerializer.SerializeToUtf8Bytes(payload);
            byte[] packet = new byte[1 + body.Length];
            packet[0] = (byte)type;
            Array.Copy(body, 0, packet, 1, body.Length);

            byte[] length = BitConverter.GetBytes(packet.Length);

            await _stream.WriteAsync(length, 0, 4);
            await _stream.WriteAsync(packet, 0, packet.Length);
        }
        catch { }
    }

    private static async Task ReceiveLoopAsync()
    {
        byte[] lenBuffer = new byte[4];

        while (_isRunning && _stream != null)
        {
            try
            {
                int read = await _stream.ReadAsync(lenBuffer, 0, 4);
                if (read < 4) break;

                int packetLength = BitConverter.ToInt32(lenBuffer, 0);
                byte[] packetData = new byte[packetLength];

                int totalRead = 0;
                while (totalRead < packetLength)
                {
                    int chunk = await _stream.ReadAsync(packetData, totalRead, packetLength - totalRead);
                    if (chunk == 0) break;
                    totalRead += chunk;
                }

                byte packetTypeByte = packetData[0];
                var jsonSpan = packetData.AsSpan(1);
                var packetType = (PacketType)packetTypeByte;

                switch (packetType)
                {
                    case PacketType.LoginResponse:
                    case PacketType.RegisterResponse:
                        var auth = JsonSerializer.Deserialize<AuthResponseDTO>(jsonSpan);
                        if (auth != null)
                        {
                            OnAuthResponseReceived?.Invoke(auth);
                        }
                        break;

                    case PacketType.ErrorMessage:
                        var errorMsg = JsonSerializer.Deserialize<string>(jsonSpan);
                        if (errorMsg != null)
                        {
                            OnErrorMessageReceived?.Invoke(errorMsg);
                        }
                        break;

                    case PacketType.RoomStateResponse:
                        var state = JsonSerializer.Deserialize<RoomStateDTO>(jsonSpan);
                        if (state != null)
                        {
                            OnRoomStateReceived?.Invoke(state);
                        }
                        break;
                }
            }
            catch
            {
                break;
            }
        }
    }

    public static void Disconnect()
    {
        _isRunning = false;
        _stream?.Close();
        _client?.Close();
    }
}