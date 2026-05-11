using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace RaceTheSpire.Networking;

public static class RaceNetMessageBridge
{
    private static INetGameService? _registeredService;

    public static void RegisterHandler(INetGameService service)
    {
        if (ReferenceEquals(_registeredService, service)) return;

        _registeredService = service;
        service.RegisterMessageHandler<RaceOpponentStateNetMessage>(OnOpponentStateReceived);
        Log.Info($"[RaceTheSpire] Handler registered on NetService (type={service.Type})");
    }

    public static void BroadcastToClients(List<OpponentTeam> teams)
    {
        var runManager = RunManager.Instance;
        if (runManager?.NetService == null) return;
        if (runManager.NetService.Type != NetGameType.Host) return;

        var allPlayers = teams.SelectMany(t => t.Players).ToList();
        var msg = new RaceOpponentStateNetMessage
        {
            Players = allPlayers.Select(RacePlayerStatePacket.FromData).ToList()
        };
        runManager.NetService.SendMessage(msg);
    }

    private static void OnOpponentStateReceived(RaceOpponentStateNetMessage message, ulong senderId)
    {
        if (message.Players == null) return;

        var players = message.Players.Select(p => p.ToData()).ToList();
        var team = new OpponentTeam { SlotId = "host_relay", Players = players };
        RaceState.UpdateOpponents(new List<OpponentTeam> { team });
        Log.Info($"[RaceTheSpire] Received opponent state from host: {players.Count} players");
    }
}