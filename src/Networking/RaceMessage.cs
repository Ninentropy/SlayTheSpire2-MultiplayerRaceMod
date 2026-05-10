using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Sts2_4v4_Mod.Networking;

public class PlayerStateData
{
    [JsonPropertyName("player_name")]
    public string PlayerName { get; set; } = "";

    [JsonPropertyName("character")]
    public string Character { get; set; } = "";

    [JsonPropertyName("act_index")]
    public int ActIndex { get; set; }

    [JsonPropertyName("current_coord")]
    public CoordData? CurrentCoord { get; set; }

    [JsonPropertyName("visited_coords")]
    public List<CoordData> VisitedCoords { get; set; } = new();

    [JsonPropertyName("hp")]
    public int Hp { get; set; }

    [JsonPropertyName("max_hp")]
    public int MaxHp { get; set; }

    [JsonPropertyName("floor")]
    public int Floor { get; set; }
}

public class CoordData
{
    [JsonPropertyName("col")]
    public int Col { get; set; }

    [JsonPropertyName("row")]
    public int Row { get; set; }
}

public class RoomStateUpdateMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "room_state_update";

    [JsonPropertyName("players")]
    public List<PlayerStateData> Players { get; set; } = new();
}

public class OpponentRoomStateMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "opponent_room_state";

    [JsonPropertyName("players")]
    public List<PlayerStateData> Players { get; set; } = new();
}
