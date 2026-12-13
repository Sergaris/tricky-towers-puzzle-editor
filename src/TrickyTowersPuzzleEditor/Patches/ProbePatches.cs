using System.Text;
using HarmonyLib;
using TrickyTowersPuzzleEditor.Logic;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// Read-only probe on GeneratePositions. With ProbeOnly/ProbeLogging also logs prefab collider bounds (M4).
    /// Never leaves live physics prefabs in the world (round-2 N4).
    /// </summary>
    [HarmonyPatch(typeof(PuzzleObstaclePositionGenerator), "GeneratePositions")]
    internal static class GeneratePositionsProbe
    {
        private static bool _loggedBounds;
        private static readonly Vector3 FarAway = new Vector3(-10000f, -10000f, 0f);

        private static void Postfix(float towerHeight, float targetHeight, float cameraOffset, Vector3[] __result)
        {
            if (!Plugin.ProbeLogging.Value && !Plugin.ProbeOnly.Value) return;

            var sb = new StringBuilder();
            sb.AppendFormat("[probe] GeneratePositions(towerHeight={0:F2}, targetHeight={1:F2}, cameraOffset={2:F2}) rows {3}..{4} ->",
                towerHeight, targetHeight, cameraOffset,
                Mathf.CeilToInt(towerHeight) + 1, Mathf.FloorToInt(targetHeight - cameraOffset));
            if (__result != null)
                foreach (var p in __result) sb.AppendFormat(" ({0:F1},{1:F1})", p.x, p.y);
            Plugin.Log.LogInfo(sb.ToString());

            if (!_loggedBounds)
            {
                _loggedBounds = true;
                LogPrefabColliderBounds();
            }
        }

        private static void LogPrefabColliderBounds()
        {
            try
            {
                ResourceManager rm = Singleton<ResourceManager>.instance;
                if (rm == null)
                {
                    Plugin.Log.LogInfo("[probe] ResourceManager missing — cannot log prefab collider bounds");
                    return;
                }
                bool adopted = false;
                for (int v = 1; v <= 11; v++)
                {
                    string name = "FLOOR_PUZZLE_PRO_PIECE_" + v;
                    GameObject sample = null;
                    bool owned = false;
                    try
                    {
                        sample = TryGetPrefabSample(rm, name, out owned);
                        if (sample == null)
                        {
                            Plugin.Log.LogInfo("[probe] " + name + " sample unavailable");
                            continue;
                        }
                        BoxCollider2D box = sample.GetComponentInChildren<BoxCollider2D>(true);
                        if (box != null)
                        {
                            Vector2 size = box.size;
                            Vector2 offset = box.offset;
                            Plugin.Log.LogInfo(string.Format(
                                "[probe] {0} BoxCollider2D size=({1:F3},{2:F3}) offset=({3:F3},{4:F3}) layer={5}",
                                name, size.x, size.y, offset.x, offset.y, sample.layer));
                            if (!adopted)
                            {
                                Editor.Validity.OverlapSize = new Vector2(
                                    Mathf.Max(0.1f, size.x * 0.95f),
                                    Mathf.Max(0.1f, size.y * 0.95f));
                                adopted = true;
                                Plugin.Log.LogInfo(string.Format(
                                    "[probe] Validity.OverlapSize set to ({0:F3},{1:F3}) from {2} (default was {3:F1})",
                                    Editor.Validity.OverlapSize.x, Editor.Validity.OverlapSize.y, name,
                                    ObstacleGrid.OverlapBoxSize));
                            }
                        }
                        else
                        {
                            Collider2D any = sample.GetComponentInChildren<Collider2D>(true);
                            Plugin.Log.LogInfo("[probe] " + name + " collider=" + (any != null ? any.GetType().Name : "none"));
                        }
                    }
                    finally
                    {
                        if (owned && sample != null)
                            Object.Destroy(sample);
                    }
                }
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("[probe] prefab bounds log failed: " + e.Message);
            }
        }

        /// <summary>
        /// Prefer a non-instantiated prefab via GetByName; otherwise instantiate far away with physics off.
        /// </summary>
        private static GameObject TryGetPrefabSample(ResourceManager rm, string name, out bool ownedInstance)
        {
            ownedInstance = false;
            try
            {
                UnityEngine.Object raw = rm.GetByName(name);
                GameObject asGo = raw as GameObject;
                if (asGo != null)
                    return asGo;
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogInfo("[probe] GetByName(" + name + ") unavailable: " + e.Message);
            }

            GameObject go = null;
            try
            {
                go = rm.InstantiateByName(name);
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogInfo("[probe] InstantiateByName(" + name + ") failed: " + e.Message);
                return null;
            }
            if (go == null) return null;

            ownedInstance = true;
            // Disable immediately so OverlapBox / bricks never see this sample (N4).
            go.SetActive(false);
            go.transform.position = FarAway;
            Collider2D[] cols = go.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null) cols[i].enabled = false;
            }
            Rigidbody2D[] rbs = go.GetComponentsInChildren<Rigidbody2D>(true);
            for (int i = 0; i < rbs.Length; i++)
            {
                if (rbs[i] != null) rbs[i].simulated = false;
            }
            return go;
        }
    }
}
