using System.Text;
using HarmonyLib;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Patches
{
    // Read-only probes: confirm in a real game session that the hook points from docs/GAME_API.md fire
    // and log the coordinates vanilla uses. They never change arguments or results.

    [HarmonyPatch(typeof(EndlessPuzzleGameModePlayController), "_SpawnBlocks")]
    internal static class SpawnBlocksProbe
    {
        private static void Prefix()
        {
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[probe] EndlessPuzzleGameModePlayController._SpawnBlocks()");
        }
    }

    [HarmonyPatch(typeof(PuzzleObstaclePositionGenerator), "GeneratePositions")]
    internal static class GeneratePositionsProbe
    {
        private static void Postfix(float towerHeight, float targetHeight, float cameraOffset, Vector3[] __result)
        {
            if (!Plugin.ProbeLogging.Value) return;
            var sb = new StringBuilder();
            sb.AppendFormat("[probe] GeneratePositions(towerHeight={0:F2}, targetHeight={1:F2}, cameraOffset={2:F2}) rows {3}..{4} ->",
                towerHeight, targetHeight, cameraOffset,
                Mathf.CeilToInt(towerHeight) + 1, Mathf.FloorToInt(targetHeight - cameraOffset));
            if (__result != null)
                foreach (var p in __result) sb.AppendFormat(" ({0:F1},{1:F1})", p.x, p.y);
            Plugin.Log.LogInfo(sb.ToString());
        }
    }
}
