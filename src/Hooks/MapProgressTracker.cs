using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using RaceTheSpire.Networking;

namespace RaceTheSpire.Hooks;

// Maintains a cross-act history of visited coords on the host side.
// RunState.VisitedMapCoords is cleared on act change, so we accumulate here.
public static class VisitedHistory
{
    private static readonly List<CoordData> _allVisited = new();
    private static int _lastActIndex = -1;

    public static void Clear()
    {
        _allVisited.Clear();
        _lastActIndex = -1;
    }

    public static List<CoordData> GetAllVisited(RunState state)
    {
        int currentAct = state.CurrentActIndex;

        // If act changed, the coords we had from the previous snapshot are
        // already in _allVisited — just make sure we don't re-add them.
        if (currentAct != _lastActIndex)
        {
            _lastActIndex = currentAct;
        }

        // Merge current act's coords into the history (dedup by act+col+row).
        foreach (var coord in state.VisitedMapCoords)
        {
            var cd = new CoordData { Col = coord.col, Row = coord.row, Act = currentAct };
            if (!_allVisited.Exists(c => c.Col == cd.Col && c.Row == cd.Row && c.Act == cd.Act))
            {
                _allVisited.Add(cd);
            }
        }

        return new List<CoordData>(_allVisited);
    }
}

[HarmonyPatch(typeof(MoveToMapCoordAction), "ExecuteAction")]
public static class MapProgressTracker
{
    public static void Postfix()
    {
        var runManager = RunManager.Instance;
        if (runManager == null) return;
        var state = runManager.DebugOnlyGetState();
        if (state == null) return;

        var type = runManager.NetService?.Type;
        if (type != NetGameType.Host && type != NetGameType.Singleplayer) return;

        SendRoomState(runManager, state);
    }

    public static void SendRoomState(RunManager runManager, RunState state)
    {
        if (state == null) return;

        var allVisited = VisitedHistory.GetAllVisited(state);
        var players = new List<PlayerStateData>();

        foreach (var player in state.Players)
        {
            var playerData = new PlayerStateData
            {
                PlayerName = $"Player_{player.NetId}",
                Character = player.Character?.GetType().Name ?? "Unknown",
                ActIndex = state.CurrentActIndex,
                Hp = (int)player.Creature.CurrentHp,
                MaxHp = (int)player.Creature.MaxHp,
                Floor = state.TotalFloor,
                VisitedCoords = allVisited
            };

            var currentCoord = state.CurrentMapCoord;
            if (currentCoord.HasValue)
            {
                playerData.CurrentCoord = new CoordData
                {
                    Col = currentCoord.Value.col,
                    Row = currentCoord.Value.row,
                    Act = state.CurrentActIndex
                };
            }

            players.Add(playerData);
        }

        RaceWebSocketClient.SendRoomState(players);
        Log.Info($"[RaceTheSpire] Sent room state: {players.Count} players, floor {state.TotalFloor}, visited {allVisited.Count} total nodes");
    }
}

[HarmonyPatch(typeof(RunManager), "InitializeShared")]
public static class RunManagerInitPatch
{
    public static void Postfix(RunManager __instance)
    {
        if (__instance.NetService == null) return;

        RaceNetMessageBridge.RegisterHandler(__instance.NetService);

        var type = __instance.NetService.Type;
        if (type == NetGameType.Host || type == NetGameType.Singleplayer)
        {
            VisitedHistory.Clear();
            var state = __instance.DebugOnlyGetState();
            var seed = state?.Rng?.StringSeed ?? "";
            Log.Info($"[RaceTheSpire] This player is {type} — connecting to relay WebSocket (seed='{seed}').");
            RaceWebSocketClient.Start(seed);
        }
        else
        {
            Log.Info($"[RaceTheSpire] This player is {type} — skipping WebSocket (will receive opponent state from host).");
        }
    }
}

[HarmonyPatch(typeof(RunManager), "CleanUp")]
public static class RunManagerCleanUpPatch
{
    public static void Prefix(RunManager __instance)
    {
        var type = __instance.NetService?.Type;
        if (type == NetGameType.Host || type == NetGameType.Singleplayer)
        {
            RaceWebSocketClient.SendRunEnded();
            RaceWebSocketClient.Stop();
            Log.Info("[RaceTheSpire] Run ended — disconnected from relay WebSocket, slot freed.");
        }
        VisitedHistory.Clear();
        Networking.RaceState.Clear();
    }
}