using System.Collections.Concurrent;
using System.Net.Sockets;
using CloseQuarter.Shared.DTOs;

namespace CloseQuarter.Server.Rooms;

public class RoomManager
{
    private readonly ConcurrentDictionary<string, Room> _rooms = new();

    public Room CreateRoom(RoomType type, string username, TcpClient socket)
    {
        string code = GenerateRoomCode();
        var room = new Room(code, type);
        room.AddPlayer(username, socket);
        _rooms[code] = room;
        return room;
    }

    public Room? FindMatchmakingRoom(string username, TcpClient socket)
    {
        foreach (var room in _rooms.Values)
        {
            if (room.Type == RoomType.Matchmaking && !room.IsFull && !room.IsInMatch)
            {
                if (room.AddPlayer(username, socket))
                {
                    return room;
                }
            }
        }

        return CreateRoom(RoomType.Matchmaking, username, socket);
    }

    public Room? GetRoom(string roomCode)
    {
        _rooms.TryGetValue(roomCode, out var room);
        return room;
    }

    public Room? JoinRoom(string roomCode, string username, TcpClient socket)
    {
        if (_rooms.TryGetValue(roomCode, out var room))
        {
            if (room.AddPlayer(username, socket))
            {
                return room;
            }
        }
        return null;
    }

    public Room? HandleSelectCharacter(SelectCharacterRequestDTO dto)
    {
        if (_rooms.TryGetValue(dto.RoomCode, out var room))
        {
            room.SetCharacter(dto.Username, dto.CharacterId);
            return room;
        }
        return null;
    }

    public Room? HandleSetReady(SetReadyRequestDTO dto)
    {
        if (_rooms.TryGetValue(dto.RoomCode, out var room))
        {
            if (!dto.IsReady && room.IsInMatch)
            {
                room.IsInMatch = false;
                if (room.Player1 != null) room.SetReady(room.Player1.Username, false);
                if (room.Player2 != null) room.SetReady(room.Player2.Username, false);
                return room;
            }

            room.SetReady(dto.Username, dto.IsReady);

            if (room.AreBothPlayersReady())
            {
                room.IsInMatch = true;
            }

            return room;
        }
        return null;
    }

    public Room? RemovePlayerFromAll(string username)
    {
        foreach (var room in _rooms.Values)
        {
            if (room.Player1?.Username == username || room.Player2?.Username == username)
            {
                room.RemovePlayer(username);
                if (room.IsEmpty)
                {
                    _rooms.TryRemove(room.RoomCode, out _);
                    return null;
                }
                return room;
            }
        }
        return null;
    }

    private string GenerateRoomCode()
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        var random = new Random();
        string code;
        do
        {
            code = new string(Enumerable.Repeat(chars, 6).Select(s => s[random.Next(s.Length)]).ToArray());
        } while (_rooms.ContainsKey(code));

        return code;
    }
}