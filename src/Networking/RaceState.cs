using System.Collections.Generic;
using System.Threading;

namespace RaceTheSpire.Networking;

public class OpponentTeam
{
    public string SlotId { get; set; } = "";
    public List<PlayerStateData> Players { get; set; } = new();
}

public static class RaceState
{
    private static readonly Lock _lock = new();
    private static List<OpponentTeam> _opponents = new();
    private static long _version;

    public static long Version => Interlocked.Read(ref _version);

    public static List<OpponentTeam> GetOpponentTeams()
    {
        lock (_lock)
        {
            return new List<OpponentTeam>(_opponents);
        }
    }

    // Flattened view for renderers that don't care about team grouping
    public static List<PlayerStateData> GetAllOpponentPlayers()
    {
        lock (_lock)
        {
            var all = new List<PlayerStateData>();
            foreach (var team in _opponents)
            {
                all.AddRange(team.Players);
            }
            return all;
        }
    }

    public static void UpdateOpponents(List<OpponentTeam> teams)
    {
        lock (_lock)
        {
            _opponents = teams;
            Interlocked.Increment(ref _version);
        }
    }

    public static void Clear()
    {
        lock (_lock)
        {
            _opponents.Clear();
            Interlocked.Increment(ref _version);
        }
    }
}
