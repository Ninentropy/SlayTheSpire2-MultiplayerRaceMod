using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;

namespace Sts2_4v4_Mod;

[ModInitializer("Initialize")]
public static class ModEntry
{
    private static Harmony? _harmony;

    public static void Initialize()
    {
        Log.Info("[sts2_4v4_mod] Initializing...");

        _harmony = new Harmony("sts2_4v4_mod");
        _harmony.PatchAll(typeof(ModEntry).Assembly);

        Log.Info("[sts2_4v4_mod] Harmony patches applied.");
        Log.Info($"[sts2_4v4_mod] WebSocket target: {Config.WebSocketUrl}");
        Log.Info("[sts2_4v4_mod] WebSocket will connect when this player becomes a host of a run.");
    }
}
