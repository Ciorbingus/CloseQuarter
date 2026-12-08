using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;

namespace CloseQuarter.Server.Networking;

public class UdpRelayServer
{
    private readonly UdpClient _udpListener;
    private readonly int _port;
    private bool _isRunning = false;

    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, IPEndPoint>> _rooms = new();

    public UdpRelayServer(int port = 5001)
    {
        _port = port;
        _udpListener = new UdpClient(port);
    }

    public void Start()
    {
        _isRunning = true;
        Console.WriteLine($"[UDP Relay] Active on port {_port}...");
        Task.Run(ReceiveLoopAsync);
    }

    private async Task ReceiveLoopAsync()
    {
        while (_isRunning)
        {
            try
            {
                var result = await _udpListener.ReceiveAsync();
                byte[] buffer = result.Buffer;

                if (buffer.Length < 3) continue;

                using var ms = new MemoryStream(buffer);
                using var reader = new BinaryReader(ms);

                byte packetType = reader.ReadByte();
                string roomCode = reader.ReadString();
                string sender = reader.ReadString();

                var roomUsers = _rooms.GetOrAdd(roomCode, _ => new ConcurrentDictionary<string, IPEndPoint>());
                roomUsers[sender] = result.RemoteEndPoint;

                foreach (var kvp in roomUsers)
                {
                    if (kvp.Key != sender)
                    {
                        await _udpListener.SendAsync(buffer, buffer.Length, kvp.Value);
                    }
                }
            }
            catch (Exception ex)
            {
                if (!_isRunning) break;
                Console.WriteLine($"[UDP Relay] Error: {ex.Message}");
            }
        }
    }

    public void CleanRoom(string roomCode)
    {
        _rooms.TryRemove(roomCode, out _);
    }

    public void Stop()
    {
        _isRunning = false;
        _udpListener.Close();
    }
}