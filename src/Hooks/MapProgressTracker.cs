using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;
using Sts2_4v4_Mod.Networking;

namespace Sts2_4v4_Mod.Hooks;

[HarmonyPatch(typeof(MoveToMapCoordAction), "ExecuteAction")]
public static class MapProgressTracker
{
    public static void Postfix()
    {
        var runManager = RunManager.Instance;
        if (runManager == null) return;
        var state = runManager.DebugOnlyGetState();
        if (state == null) return;
        if (runManager.NetService?.Type != NetGameType.Host) return;

        SendRoomState(runManager, state);
    }

    public static void SendRoomState(RunManager runManager, RunState state)
    {
        if (state == null) return;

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
                VisitedCoords = new List<CoordData>()
            };

            var currentCoord = state.CurrentMapCoord;
            if (currentCoord.HasValue)
            {
                playerData.CurrentCoord = new CoordData
                {
                    Col = currentCoord.Value.col,
                    Row = currentCoord.Value.row
                };
            }

            foreach (var coord in state.VisitedMapCoords)
            {
                playerData.VisitedCoords.Add(new CoordData
                {
                    Col = coord.col,
                    Row = coord.row
                });
            }

            players.Add(playerData);
        }

        RaceWebSocketClient.SendRoomState(players);
        Log.Info($"[sts2_4v4_mod] Sent room state: {players.Count} players, floor {state.TotalFloor}");
    }
}

[HarmonyPatch(typeof(RunManager), "InitializeShared")]
public static class RunManagerInitPatch
{
    public static void Postfix(RunManager __instance)
    {
        if (__instance.NetService == null) return;

        // Always register the in-game handler — clients need it to receive
        // opponent data forwarded by their host.
        RaceNetMessageBridge.RegisterHandler(__instance.NetService);

        // Only the host of a run connects to the relay WebSocket.
        // This way 4-player rooms only consume 1 slot per room, not 4.
        if (__instance.NetService.Type == NetGameType.Host)
        {
            Log.Info("[sts2_4v4_mod] This player is HOST — connecting to relay WebSocket.");
            RaceWebSocketClient.Start();
        }
        else
        {
            Log.Info($"[sts2_4v4_mod] This player is {__instance.NetService.Type} — skipping WebSocket (will receive opponent state from host).");
        }
    }
}

[HarmonyPatch(typeof(RunManager), "CleanUp")]
public static class RunManagerCleanUpPatch
{
    public static void Prefix(RunManager __instance)
    {
        // CleanUp is called for any run end: abandon, death, victory, disconnect.
        if (__instance.NetService?.Type == NetGameType.Host)
        {
            RaceWebSocketClient.SendRunEnded();
            RaceWebSocketClient.Stop();
            Log.Info("[sts2_4v4_mod] Run ended — disconnected from relay WebSocket, slot freed.");
        }
        // Clear local opponent state so the map doesn't render stale data
        // when the player starts a new run.
        Networking.RaceState.Clear();
    }
}
