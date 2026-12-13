using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TrickyTowersPuzzleEditor.Logic;

namespace TrickyTowersPuzzleEditor
{
    [BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
    [BepInProcess("TrickyTowers.exe")]
    public class Plugin : BaseUnityPlugin
    {
        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<string> Mode;
        internal static ConfigEntry<string> LayoutName;
        internal static ConfigEntry<bool> ExtendedArea;
        internal static ConfigEntry<bool> ReplayAutoConfirm;
        internal static ConfigEntry<bool> ProbeLogging;
        internal static ConfigEntry<bool> ProbeOnly;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            Enabled = Config.Bind("General", "Enabled", true,
                "Master switch. false = the plugin installs no patches at all.");
            Mode = Config.Bind("General", "Mode", "Live",
                "Live | LiveRecord | Replay");
            LayoutName = Config.Bind("General", "LayoutName", "default",
                "Layout file name under BepInEx/config/TrickyTowersPuzzleEditor/layouts/<name>.json");
            ExtendedArea = Config.Bind("Editor", "ExtendedArea", false,
                "Allow rows below the vanilla rowMin down toward the floor when free.");
            ReplayAutoConfirm = Config.Bind("Editor", "ReplayAutoConfirm", false,
                "In Replay mode, auto-confirm when all prefilled cells are valid.");
            ProbeLogging = Config.Bind("Debug", "ProbeLogging", true,
                "Log editor open/confirm and GeneratePositions probes.");
            ProbeOnly = Config.Bind("Debug", "ProbeOnly", false,
                "If true: keep vanilla obstacle placement, only log GeneratePositions + prefab collider bounds (no editor).");

            if (!Enabled.Value)
            {
                Log.LogInfo("Disabled in config; no patches installed.");
                return;
            }

            try
            {
                _harmony = new Harmony(PluginInfo.Guid);
                _harmony.PatchAll(typeof(Plugin).Assembly);
                Log.LogInfo(PluginInfo.Name + " " + PluginInfo.Version + " loaded; patches installed. Mode="
                    + Mode.Value + (ProbeOnly.Value ? " ProbeOnly=true" : ""));
            }
            catch (Exception e)
            {
                Log.LogError("Failed to install patches, unpatching everything: " + e);
                try { if (_harmony != null) _harmony.UnpatchSelf(); } catch (Exception) { }
            }
        }

        private void OnDestroy()
        {
            try
            {
                if (_harmony != null) _harmony.UnpatchSelf();
            }
            catch (Exception) { }
            Editor.EditorSession.ForceClose();
        }

        internal static EditorMode ParseMode()
        {
            string m = Mode != null ? Mode.Value : "Live";
            if (string.Equals(m, "LiveRecord", StringComparison.OrdinalIgnoreCase))
                return EditorMode.LiveRecord;
            if (string.Equals(m, "Replay", StringComparison.OrdinalIgnoreCase))
                return EditorMode.Replay;
            return EditorMode.Live;
        }
    }
}
