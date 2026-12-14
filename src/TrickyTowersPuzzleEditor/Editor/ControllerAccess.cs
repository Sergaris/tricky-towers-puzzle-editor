using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Editor
{
    /// <summary>
    /// FieldRef accessors for EndlessPuzzleGameModePlayController private/protected members (ARCHITECTURE.md).
    /// Declared on the derived type so we hit the Puzzle controller's own _effectRunner, not the base field.
    /// </summary>
    internal static class ControllerAccess
    {
        public static readonly AccessTools.FieldRef<EndlessPuzzleGameModePlayController, EffectRunner> EffectRunner =
            AccessTools.FieldRefAccess<EndlessPuzzleGameModePlayController, EffectRunner>("_effectRunner");

        public static readonly AccessTools.FieldRef<EndlessPuzzleGameModePlayController, Tower> Tower =
            AccessTools.FieldRefAccess<EndlessPuzzleGameModePlayController, Tower>("_tower");

        public static readonly AccessTools.FieldRef<EndlessPuzzleGameModePlayController, GameObject> GameWorldContainer =
            AccessTools.FieldRefAccess<EndlessPuzzleGameModePlayController, GameObject>("_gameWorldContainer");

        public static readonly AccessTools.FieldRef<EndlessPuzzleGameModePlayController, DelegateEffect> EndFlowEffect =
            AccessTools.FieldRefAccess<EndlessPuzzleGameModePlayController, DelegateEffect>("_endFlowEffect");

        public static readonly AccessTools.FieldRef<EndlessPuzzleGameModePlayController, DataModelInt> BricksZapped =
            AccessTools.FieldRefAccess<EndlessPuzzleGameModePlayController, DataModelInt>("_bricksZappedModel");

        public static readonly AccessTools.FieldRef<EndlessPuzzleGameModePlayController, int> Level =
            AccessTools.FieldRefAccess<EndlessPuzzleGameModePlayController, int>("_level");

        // Protected fields live on AbstractGameModeController; FieldRefAccess by derived type still resolves them.
        public static readonly AccessTools.FieldRef<EndlessPuzzleGameModePlayController, List<AbstractGameController>> GameControllers =
            AccessTools.FieldRefAccess<EndlessPuzzleGameModePlayController, List<AbstractGameController>>("_gameControllers");

        public static readonly AccessTools.FieldRef<EndlessPuzzleGameModePlayController, Dictionary<string, GameModel>> GameModels =
            AccessTools.FieldRefAccess<EndlessPuzzleGameModePlayController, Dictionary<string, GameModel>>("_gameModels");

        public static bool TryReadHeights(EndlessPuzzleGameModePlayController ctl,
            out float towerHeight, out float targetHeight, out float cameraOffset)
        {
            towerHeight = 0f;
            targetHeight = 0f;
            cameraOffset = 0f;
            try
            {
                var controllers = GameControllers(ctl);
                var models = GameModels(ctl);
                if (controllers == null || controllers.Count == 0 || models == null) return false;
                AbstractGameController gc = controllers[0];
                GameModel gm;
                if (!models.TryGetValue(gc.id, out gm) || gm == null) return false;
                DataModelFloat tower = gm.GetDataModel<DataModelFloat>("TOWER_HEIGHT");
                DataModelFloat target = gm.GetDataModel<DataModelFloat>("TARGET_HEIGHT");
                DataModelFloat cam = gm.GetDataModel<DataModelFloat>("CAMERA_OFFSET");
                if (tower == null || target == null || cam == null) return false;
                towerHeight = tower.value;
                targetHeight = target.value;
                cameraOffset = cam.value;
                return true;
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("[editor] TryReadHeights failed: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// Visible camera bottom in world Y. Fallback = towerHeight − 20 when unread.
        /// </summary>
        public static float ReadCameraBottomEdge(EndlessPuzzleGameModePlayController ctl, float towerHeightFallback)
        {
            try
            {
                var controllers = GameControllers(ctl);
                if (controllers == null || controllers.Count == 0) return towerHeightFallback - 20f;
                AbstractGameController gc = controllers[0];
                if (gc == null || gc.zoomableCamera == null) return towerHeightFallback - 20f;
                return gc.zoomableCamera.bottomEdge;
            }
            catch (System.Exception e)
            {
                Plugin.Log.LogWarning("[editor] ReadCameraBottomEdge failed: " + e.Message);
                return towerHeightFallback - 20f;
            }
        }
    }
}
