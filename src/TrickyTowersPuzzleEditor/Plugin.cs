using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace TrickyTowersPuzzleEditor
{
    /// <summary>
    /// SKELETON (v0.0.1): loads, reads config and installs read-only "probe" patches that only log.
    /// Vanilla behaviour is unchanged. The placement editor itself is specified in docs/SPEC.md.
    /// </summary>
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    [BepInProcess("TrickyTowers.exe")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> ProbeLogging;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "Master switch. false = the plugin installs no patches at all.");
            ProbeLogging = Config.Bind("Debug", "ProbeLogging", true,
                "Log Endless Puzzle level-ups and the vanilla obstacle positions (read-only probes).");

            if (!Enabled.Value)
            {
                Log.LogInfo("Disabled in config; no patches installed.");
                return;
            }

            try
            {
                _harmony = new Harmony(PluginInfo.Guid);
                _harmony.PatchAll(typeof(Plugin).Assembly);
                Log.LogInfo(PluginInfo.Name + " " + PluginInfo.Version + " loaded; patches installed.");
            }
            catch (Exception e)
            {
                Log.LogError("Failed to install patches, unpatching everything: " + e);
                try { if (_harmony != null) _harmony.UnpatchSelf(); } catch (Exception) { }
            }
        }
    }
}
