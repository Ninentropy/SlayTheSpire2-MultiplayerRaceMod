using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace Sts2_4v4_Mod.Networking;

public static class RaceNetMessageBridge
{
    private static INetGameService? _registeredService;

    public static void RegisterHandler(INetGameService service)
    {
        // Each run creates a new NetService instance. If the reference changed,
        // the old handler is gone with the old service — register on the new one.
        if (ReferenceEquals(_registeredService, service)) return;

        _registeredService = service;
        service.RegisterMessageHandler<RaceOpponentStateNetMessage>(OnOpponentStateReceived);
        Log.Info($"[sts2_4v4_mod] Handler registered on NetService (type={service.Type})");
    }

    public static void BroadcastToClients(List<PlayerStateData> players)
    {
        var runManager = RunManager.Instance;
        if (runManager?.NetService == null) return;
        if (runManager.NetService.Type != NetGameType.Host) return;

        var msg = new RaceOpponentStateNetMessage
        {
            Players = players.Select(RacePlayerStatePacket.FromData).ToList()
        };
        runManager.NetService.SendMessage(msg);
        Log.Info($"[sts2_4v4_mod] Broadcasted opponent state to clients: {players.Count} players");
    }

    private static void OnOpponentStateReceived(RaceOpponentStateNetMessage message, ulong senderId)
    {
        if (message.Players == null) return;

        var players = message.Players.Select(p => p.ToData()).ToList();
        RaceState.UpdateOpponentPlayers(players);
        Log.Info($"[sts2_4v4_mod] Received opponent state from host: {players.Count} players");
    }
}
