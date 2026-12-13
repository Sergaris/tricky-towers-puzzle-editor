using HarmonyLib;
using TrickyTowersPuzzleEditor.Core;
using TrickyTowersPuzzleEditor.Editor;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// Postfix EndlessPuzzleGameModePlayController.Cleanup().
    /// Closes editor and clears EditedRun AFTER _FinishGame has already called RegisterScore (B1).
    /// </summary>
    [HarmonyPatch(typeof(EndlessPuzzleGameModePlayController), "Cleanup")]
    internal static class CleanupPatch
    {
        private static void Postfix()
        {
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[patch] EndlessPuzzleGameModePlayController.Cleanup() postfix");
            EditorSession.ForceClose();
            RunState.PassInputThrough = false;
            // Clear after RegisterScore (Finish → Cleanup). Prevents leak into Race/Survival/online.
            RunState.ClearEdited();
        }
    }

    /// <summary>
    /// Postfix ctor — clear edited-run flag for a fresh Endless Puzzle run.
    /// </summary>
    [HarmonyPatch(typeof(EndlessPuzzleGameModePlayController), MethodType.Constructor,
        new System.Type[] { typeof(DataModelFloat), typeof(DataModelFloat), typeof(DataModelFloat) })]
    internal static class PlayControllerCtorPatch
    {
        private static void Postfix()
        {
            RunState.ClearEdited();
            RunState.PassInputThrough = false;
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[patch] EndlessPuzzleGameModePlayController.ctor — EditedRun cleared");
        }
    }

    /// <summary>
    /// Remember the live leaderboard game-type controller for pause open/detect (B2).
    /// </summary>
    [HarmonyPatch(typeof(SinglePlayerLeaderboardGameTypeController), MethodType.Constructor,
        new System.Type[]
        {
            typeof(GameSetupData),
            typeof(string),
            typeof(AbstractGameMode),
            typeof(SinglePlayerLeaderboardGameModeModel),
            typeof(IUser)
        })]
    internal static class LeaderboardGameTypeCtorPatch
    {
        private static void Postfix(SinglePlayerLeaderboardGameTypeController __instance)
        {
            GameTypeAccess.Capture(__instance);
            // Belt-and-braces (review R2): every new leaderboard run starts clean even if Puzzle Cleanup threw.
            RunState.ClearEdited();
        }
    }
}
