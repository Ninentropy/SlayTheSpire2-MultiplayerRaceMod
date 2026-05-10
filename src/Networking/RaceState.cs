using System.Collections.Generic;
using System.Threading;

namespace Sts2_4v4_Mod.Networking;

public static class RaceState
{
    private static readonly Lock _lock = new();
    private static List<PlayerStateData> _opponentPlayers = new();
    private static long _version;

    public static long Version => Interlocked.Read(ref _version);

    public static List<PlayerStateData> GetOpponentPlayers()
    {
        lock (_lock)
        {
            return new List<PlayerStateData>(_opponentPlayers);
        }
    }

    public static void UpdateOpponentPlayers(List<PlayerStateData> players)
    {
        lock (_lock)
        {
            _opponentPlayers = players;
            Interlocked.Increment(ref _version);
        }
    }

    public static void Clear()
    {
        lock (_lock)
        {
            _opponentPlayers.Clear();
            Interlocked.Increment(ref _version);
        }
    }
}
