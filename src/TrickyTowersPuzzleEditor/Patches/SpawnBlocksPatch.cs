using HarmonyLib;
using TrickyTowersPuzzleEditor.Core;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// Prefix EndlessPuzzleGameModePlayController._SpawnBlocks.
    /// When editor is active and BRICKS_ZAPPED==0: open session and skip vanilla random spawn.
    /// ProbeOnly: leave vanilla alone (M4).
    /// </summary>
    [HarmonyPatch(typeof(EndlessPuzzleGameModePlayController), "_SpawnBlocks")]
    [HarmonyPriority(Priority.First)]
    internal static class SpawnBlocksPatch
    {
        private static bool Prefix(EndlessPuzzleGameModePlayController __instance)
        {
            if (Plugin.ProbeOnly.Value)
            {
                if (Plugin.ProbeLogging.Value)
                    Plugin.Log.LogInfo("[patch] ProbeOnly — passing through vanilla _SpawnBlocks");
                return true;
            }

            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[patch] EndlessPuzzleGameModePlayController._SpawnBlocks() prefix");

            var zapped = Editor.ControllerAccess.BricksZapped(__instance);
            if (zapped != null && zapped.value != 0)
                return true;

            if (Editor.EditorSession.TryOpen(__instance))
                return false;

            // Open failed — skip vanilla random; enqueue empty + _endFlowEffect (hard rules 1+4).
            // M6: still mark edited (score must not submit) and show a banner.
            RunState.MarkEdited();
            string msg = "Editor failed to open — 0 obstacles placed (no random). Quit/Retry if stuck.";
            Plugin.Log.LogError("[patch] " + msg);
            Editor.EditorBehaviour.ShowTransientBanner(msg, 8f);
            try
            {
                EffectRunner runner = Editor.ControllerAccess.EffectRunner(__instance);
                DelegateEffect endFlow = Editor.ControllerAccess.EndFlowEffect(__instance);
                if (runner != null && endFlow != null)
                {
                    runner.AddEffect(new DelayEffect(0.3f));
                    runner.AddEffect(endFlow);
                }
                else
                    Plugin.Log.LogError("[patch] missing EffectRunner/_endFlowEffect — Quit the run (soft-lock risk)");
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogError("[patch] empty-endFlow enqueue failed: " + e);
            }
            return false;
        }
    }
}
