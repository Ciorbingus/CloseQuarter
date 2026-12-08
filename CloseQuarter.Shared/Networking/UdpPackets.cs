using System.IO;
using System.Numerics;

namespace CloseQuarter.Shared.Networking;

public enum UdpPacketType : byte
{
    Input = 1,
    Snapshot = 2
}

public struct UdpPlayerInput
{
    public string RoomCode;
    public string SenderUsername;
    public uint Tick;
    public ushort InputFlags;

    public byte[] Serialize()
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);
        writer.Write((byte)UdpPacketType.Input);
        writer.Write(RoomCode);
        writer.Write(SenderUsername);
        writer.Write(Tick);
        writer.Write(InputFlags);
        return ms.ToArray();
    }

    public static UdpPlayerInput Deserialize(BinaryReader reader)
    {
        return new UdpPlayerInput
        {
            RoomCode = reader.ReadString(),
            SenderUsername = reader.ReadString(),
            Tick = reader.ReadUInt32(),
            InputFlags = reader.ReadUInt16()
        };
    }
}

public struct UdpHostSnapshot
{
    public string RoomCode;
    public string SenderUsername;
    public uint Tick;
    public float MatchTimer;
    public float P1Health;
    public float P2Health;

    public Vector3 P1Pos;
    public float P1RotY;
    public byte P1State;

    public Vector3 P2Pos;
    public float P2RotY;
    public byte P2State;

    public byte[] Serialize()
    {
        using var ms = new MemoryStream();
        using var writer = new BinaryWriter(ms);
        writer.Write((byte)UdpPacketType.Snapshot);
        writer.Write(RoomCode);
        writer.Write(SenderUsername);
        writer.Write(Tick);
        writer.Write(MatchTimer);
        writer.Write(P1Health);
        writer.Write(P2Health);

        writer.Write(P1Pos.X); writer.Write(P1Pos.Y); writer.Write(P1Pos.Z);
        writer.Write(P1RotY);
        writer.Write(P1State);

        writer.Write(P2Pos.X); writer.Write(P2Pos.Y); writer.Write(P2Pos.Z);
        writer.Write(P2RotY);
        writer.Write(P2State);

        return ms.ToArray();
    }

    public static UdpHostSnapshot Deserialize(BinaryReader reader)
    {
        var s = new UdpHostSnapshot
        {
            RoomCode = reader.ReadString(),
            SenderUsername = reader.ReadString(),
            Tick = reader.ReadUInt32(),
            MatchTimer = reader.ReadSingle(),
            P1Health = reader.ReadSingle(),
            P2Health = reader.ReadSingle()
        };

        s.P1Pos = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        s.P1RotY = reader.ReadSingle();
        s.P1State = reader.ReadByte();

        s.P2Pos = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        s.P2RotY = reader.ReadSingle();
        s.P2State = reader.ReadByte();

        return s;
    }
}