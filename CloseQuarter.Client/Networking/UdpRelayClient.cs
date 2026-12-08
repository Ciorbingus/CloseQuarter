using System.IO;
using System.Net;
using System.Net.Sockets;
using CloseQuarter.Client.Managers;
using CloseQuarter.Shared.Networking;

namespace CloseQuarter.Client.Networking;

public static class UdpRelayClient
{
    private static UdpClient? _client;
    private static IPEndPoint? _serverEndpoint;
    private static bool _isRunning = false;

    private static readonly object _lock = new();
    private static ushort _latestOpponentFlags = (ushort)InputFlags.None;
    private static uint _latestOpponentTick = 0;
    private static UdpHostSnapshot? _latestSnapshot = null;

    public static ushort LatestOpponentFlags
    {
        get { lock (_lock) return _latestOpponentFlags; }
    }

    public static UdpHostSnapshot? LatestSnapshot
    {
        get { lock (_lock) return _latestSnapshot; }
    }

    public static void Start(string serverIp, int port, string roomCode, string username)
    {
        Stop();

        try
        {
            _client = new UdpClient(0);
            IPAddress ip = IPAddress.TryParse(serverIp, out var parsed)
                ? parsed
                : Dns.GetHostAddresses(serverIp).First(a => a.AddressFamily == AddressFamily.InterNetwork);

            _serverEndpoint = new IPEndPoint(ip, port);
            _isRunning = true;

            SendInput(roomCode, username, 0, (ushort)InputFlags.None);

            Task.Run(ReceiveLoopAsync);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[UDP Client] Failed to start: {ex.Message}");
        }
    }

    public static void SendInput(string roomCode, string username, uint tick, ushort flags)
    {
        if (!_isRunning || _client == null || _serverEndpoint == null) return;

        try
        {
            var packet = new UdpPlayerInput
            {
                RoomCode = roomCode,
                SenderUsername = username,
                Tick = tick,
                InputFlags = flags
            };

            byte[] data = packet.Serialize();
            _client.Send(data, data.Length, _serverEndpoint);
        }
        catch { }
    }

    public static void SendSnapshot(UdpHostSnapshot snapshot)
    {
        if (!_isRunning || _client == null || _serverEndpoint == null) return;

        try
        {
            byte[] data = snapshot.Serialize();
            _client.Send(data, data.Length, _serverEndpoint);
        }
        catch { }
    }

    private static async Task ReceiveLoopAsync()
    {
        while (_isRunning && _client != null)
        {
            try
            {
                var result = await _client.ReceiveAsync();
                using var ms = new MemoryStream(result.Buffer);
                using var reader = new BinaryReader(ms);

                byte packetType = reader.ReadByte();

                if (packetType == (byte)UdpPacketType.Input)
                {
                    var input = UdpPlayerInput.Deserialize(reader);
                    lock (_lock)
                    {
                        if (input.Tick >= _latestOpponentTick)
                        {
                            _latestOpponentTick = input.Tick;
                            _latestOpponentFlags = input.InputFlags;
                        }
                    }
                }
                else if (packetType == (byte)UdpPacketType.Snapshot)
                {
                    var snap = UdpHostSnapshot.Deserialize(reader);
                    lock (_lock)
                    {
                        if (_latestSnapshot == null || snap.Tick >= _latestSnapshot.Value.Tick)
                        {
                            _latestSnapshot = snap;
                        }
                    }
                }
            }
            catch { break; }
        }
    }

    public static void Stop()
    {
        _isRunning = false;
        lock (_lock)
        {
            _latestOpponentFlags = (ushort)InputFlags.None;
            _latestOpponentTick = 0;
            _latestSnapshot = null;
        }
        try
        {
            _client?.Close();
            _client?.Dispose();
        }
        catch { }
        _client = null;
    }
}