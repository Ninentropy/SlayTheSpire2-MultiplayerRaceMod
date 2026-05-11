using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace RaceTheSpire;

[ModInitializer("Initialize")]
public static class ModEntry
{
    private static Harmony? _harmony;

    public static void Initialize()
    {
        Log.Info("[RaceTheSpire] Initializing...");

        _harmony = new Harmony("RaceTheSpire");
        _harmony.PatchAll(typeof(ModEntry).Assembly);

        Log.Info("[RaceTheSpire] Harmony patches applied.");
        Log.Info($"[RaceTheSpire] WebSocket target: {Config.WebSocketUrl}");
        Log.Info("[RaceTheSpire] WebSocket will connect when this player becomes a host of a run.");
    }
}
