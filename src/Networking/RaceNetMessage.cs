using System.Collections.Generic;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;

namespace Sts2_4v4_Mod.Networking;

public struct RacePlayerStatePacket : IPacketSerializable
{
    public string PlayerName;
    public string Character;
    public int ActIndex;
    public int CurrentCol;
    public int CurrentRow;
    public bool HasCurrentCoord;
    public List<(int col, int row)> VisitedCoords;
    public int Hp;
    public int MaxHp;
    public int Floor;

    public void Serialize(PacketWriter writer)
    {
        writer.WriteString(PlayerName ?? "");
        writer.WriteString(Character ?? "");
        writer.WriteInt(ActIndex);
        writer.WriteBool(HasCurrentCoord);
        if (HasCurrentCoord)
        {
            writer.WriteInt(CurrentCol);
            writer.WriteInt(CurrentRow);
        }
        writer.WriteInt(VisitedCoords?.Count ?? 0);
        if (VisitedCoords != null)
        {
            foreach (var (col, row) in VisitedCoords)
            {
                writer.WriteInt(col);
                writer.WriteInt(row);
            }
        }
        writer.WriteInt(Hp);
        writer.WriteInt(MaxHp);
        writer.WriteInt(Floor);
    }

    public void Deserialize(PacketReader reader)
    {
        PlayerName = reader.ReadString();
        Character = reader.ReadString();
        ActIndex = reader.ReadInt();
        HasCurrentCoord = reader.ReadBool();
        if (HasCurrentCoord)
        {
            CurrentCol = reader.ReadInt();
            CurrentRow = reader.ReadInt();
        }
        int count = reader.ReadInt();
        VisitedCoords = new List<(int, int)>(count);
        for (int i = 0; i < count; i++)
        {
            int col = reader.ReadInt();
            int row = reader.ReadInt();
            VisitedCoords.Add((col, row));
        }
        Hp = reader.ReadInt();
        MaxHp = reader.ReadInt();
        Floor = reader.ReadInt();
    }

    public static RacePlayerStatePacket FromData(PlayerStateData data)
    {
        var packet = new RacePlayerStatePacket
        {
            PlayerName = data.PlayerName,
            Character = data.Character,
            ActIndex = data.ActIndex,
            HasCurrentCoord = data.CurrentCoord != null,
            CurrentCol = data.CurrentCoord?.Col ?? 0,
            CurrentRow = data.CurrentCoord?.Row ?? 0,
            Hp = data.Hp,
            MaxHp = data.MaxHp,
            Floor = data.Floor,
            VisitedCoords = new List<(int, int)>()
        };
        foreach (var coord in data.VisitedCoords)
        {
            packet.VisitedCoords.Add((coord.Col, coord.Row));
        }
        return packet;
    }

    public PlayerStateData ToData()
    {
        var data = new PlayerStateData
        {
            PlayerName = PlayerName,
            Character = Character,
            ActIndex = ActIndex,
            CurrentCoord = HasCurrentCoord ? new CoordData { Col = CurrentCol, Row = CurrentRow } : null,
            Hp = Hp,
            MaxHp = MaxHp,
            Floor = Floor,
            VisitedCoords = new List<CoordData>()
        };
        if (VisitedCoords != null)
        {
            foreach (var (col, row) in VisitedCoords)
            {
                data.VisitedCoords.Add(new CoordData { Col = col, Row = row });
            }
        }
        return data;
    }
}

public struct RaceOpponentStateNetMessage : INetMessage
{
    public List<RacePlayerStatePacket> Players;

    public bool ShouldBroadcast => false;
    public NetTransferMode Mode => NetTransferMode.Reliable;
    public LogLevel LogLevel => LogLevel.Debug;

    public void Serialize(PacketWriter writer)
    {
        writer.WriteInt(Players?.Count ?? 0);
        if (Players != null)
        {
            foreach (var player in Players)
            {
                writer.Write(player);
            }
        }
    }

    public void Deserialize(PacketReader reader)
    {
        int count = reader.ReadInt();
        Players = new List<RacePlayerStatePacket>(count);
        for (int i = 0; i < count; i++)
        {
            Players.Add(reader.Read<RacePlayerStatePacket>());
        }
    }
}
