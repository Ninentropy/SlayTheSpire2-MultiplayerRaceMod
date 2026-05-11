using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Logging;

namespace RaceTheSpire.Networking;

public static class RaceWebSocketClient
{
    private static ClientWebSocket? _ws;
    private static CancellationTokenSource? _cts;
    private static Task? _receiveTask;
    private static bool _running;
    private static string _seed = "";

    public static bool IsConnected => _ws?.State == WebSocketState.Open;

    public static void Start(string seed)
    {
        if (_running) return;
        _running = true;
        _seed = seed ?? "";
        _cts = new CancellationTokenSource();
        _receiveTask = Task.Run(() => ConnectionLoop(_cts.Token));
    }

    private static string BuildConnectUrl()
    {
        var baseUrl = Config.WebSocketUrl;
        if (string.IsNullOrEmpty(_seed)) return baseUrl;
        var sep = baseUrl.Contains('?') ? "&" : "?";
        return $"{baseUrl}{sep}seed={Uri.EscapeDataString(_seed)}";
    }

    public static void Stop()
    {
        _running = false;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    public static void SendRoomState(List<PlayerStateData> players)
    {
        if (!IsConnected) return;

        var msg = new RoomStateUpdateMessage { Players = players };
        var json = JsonSerializer.Serialize(msg);
        _ = SendAsync(json);
    }

    public static void SendRunEnded()
    {
        if (!IsConnected) return;
        var json = "{\"type\":\"run_ended\"}";
        _ = SendAsync(json);
        Log.Info("[RaceTheSpire] Sent run_ended notification.");
    }

    private static async Task ConnectionLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ConnectAndReceive(ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                Log.Warn($"[RaceTheSpire] WebSocket error: {ex.Message}");
            }

            if (!ct.IsCancellationRequested)
            {
                await Task.Delay(3000, ct);
            }
        }
    }

    private static async Task ConnectAndReceive(CancellationToken ct)
    {
        _ws?.Dispose();
        _ws = new ClientWebSocket();

        var url = BuildConnectUrl();
        Log.Info($"[RaceTheSpire] Connecting to {url}...");
        await _ws.ConnectAsync(new Uri(url), ct);
        Log.Info($"[RaceTheSpire] WebSocket connected (seed='{_seed}').");

        var buffer = new byte[8192];
        var messageBuffer = new StringBuilder();

        while (_ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            var result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), ct);

            if (result.MessageType == WebSocketMessageType.Close)
            {
                Log.Info("[RaceTheSpire] WebSocket closed by server.");
                break;
            }

            messageBuffer.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));

            if (result.EndOfMessage)
            {
                HandleMessage(messageBuffer.ToString());
                messageBuffer.Clear();
            }
        }
    }

    private static void HandleMessage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var type = doc.RootElement.GetProperty("type").GetString();

            if (type == "all_opponents_state")
            {
                var msg = JsonSerializer.Deserialize<AllOpponentsStateMessage>(json);
                if (msg?.Opponents != null)
                {
                    var teams = new List<OpponentTeam>();
                    foreach (var opp in msg.Opponents)
                    {
                        teams.Add(new OpponentTeam
                        {
                            SlotId = opp.Slot,
                            Players = opp.Players
                        });
                    }
                    RaceState.UpdateOpponents(teams);
                    RaceNetMessageBridge.BroadcastToClients(teams);
                }
            }
        }
        catch (Exception ex)
        {
            Log.Warn($"[RaceTheSpire] Failed to parse message: {ex.Message}");
        }
    }

    private static async Task SendAsync(string message)
    {
        if (_ws?.State != WebSocketState.Open) return;

        try
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            await _ws.SendAsync(
                new ArraySegment<byte>(bytes),
                WebSocketMessageType.Text,
                true,
                _cts?.Token ?? CancellationToken.None);
        }
        catch (Exception ex)
        {
            Log.Warn($"[RaceTheSpire] Send failed: {ex.Message}");
        }
    }
}
