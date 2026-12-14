using System;
using HarmonyLib;
using TrickyTowersPuzzleEditor.Core;
using TrickyTowersPuzzleEditor.Editor;
using TrickyTowersPuzzleEditor.Logic;

namespace TrickyTowersPuzzleEditor.Patches
{
    /// <summary>
    /// EndlessPuzzleGameModePlayController.Cleanup — clear gate even if vanilla throws (round-9 m3).
    /// Vanilla unsubscribes valueChanged without null-checks; models may be null before PLAY.
    /// Postfix covers the success path; Finalizer always runs (success or throw) and is idempotent.
    /// </summary>
    [HarmonyPatch(typeof(EndlessPuzzleGameModePlayController), "Cleanup")]
    internal static class CleanupPatch
    {
        private static void Postfix()
        {
            ApplyCleanupSideEffects("postfix");
        }

        /// <summary>
        /// HarmonyX finalizer: runs after return or exception; return __exception unchanged to rethrow.
        /// </summary>
        private static Exception Finalizer(Exception __exception)
        {
            ApplyCleanupSideEffects(__exception != null ? "finalizer-after-throw" : "finalizer");
            return __exception;
        }

        internal static void ApplyCleanupSideEffects(string reason)
        {
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[patch] EndlessPuzzle Cleanup side-effects (" + reason + ")");
            try { EditorSession.ForceClose(); } catch { }
            RunState.PassInputThrough = false;
            FallSpeedRuntime.ReleasePuzzleController();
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
            RunState.ResetForNewController();
            if (EditedRunGate.ShouldMarkForSpeed(Plugin.CurrentFallFactor()))
                RunState.MarkEdited();
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[patch] EndlessPuzzleGameModePlayController.ctor — EditedRun="
                    + RunState.EditedRun + " factor=" + Plugin.CurrentFallFactor());
        }
    }

    /// <summary>
    /// Remember the live leaderboard game-type controller for pause open/detect (B2).
    /// Real order: Mode._Init → PlayController ctor → THEN this ctor. ClearEdited here wipes
    /// earlier marks; remake for Endless Puzzle + active speed patches + factor ≠ 1 (round-7 B1).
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
        // __2 = AbstractGameMode (3rd ctor arg): GameSetupData, string, AbstractGameMode, …
        private static void Postfix(
            SinglePlayerLeaderboardGameTypeController __instance,
            AbstractGameMode __2)
        {
            GameTypeAccess.Capture(__instance);
            RunState.ClearEdited();
            bool isPuzzle = __2 is EndlessPuzzleGameMode;
            if (EditedRunMarkPolicy.ShouldRemakeAfterGameTypeClear(
                    isPuzzle, Plugin.CurrentFallFactor(), FallSpeedRuntime.SpeedPatchesActive))
            {
                RunState.MarkEdited();
                if (Plugin.ProbeLogging.Value)
                    Plugin.Log.LogInfo("[patch] LeaderboardGTC ctor — remade EditedRun for Endless Puzzle speed factor="
                        + Plugin.CurrentFallFactor());
            }
            else if (Plugin.ProbeLogging.Value)
            {
                Plugin.Log.LogInfo("[patch] LeaderboardGTC ctor — EditedRun cleared (puzzle="
                    + isPuzzle + " speedActive=" + FallSpeedRuntime.SpeedPatchesActive + ")");
            }
        }
    }

    /// <summary>
    /// Belt-and-braces (round-9 m3): online ELO RegisterScore must never see a stale Puzzle gate.
    /// </summary>
    [HarmonyPatch(typeof(OnlineMultiplayerGameTypeController), MethodType.Constructor,
        new System.Type[]
        {
            typeof(GameSetupData),
            typeof(GameModeModel),
            typeof(AbstractGameMode),
            typeof(GamePlayStats),
            typeof(GameSetupData.InviteMode),
            typeof(AbstractGameTypeFlowController)
        })]
    internal static class OnlineMultiplayerGameTypeCtorPatch
    {
        private static void Postfix()
        {
            FallSpeedRuntime.ReleasePuzzleController();
            RunState.ClearEdited();
            RunState.PassInputThrough = false;
            EditorSession.ForceClose();
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[patch] OnlineMultiplayerGTC ctor — EditedRun cleared");
        }
    }

    /// <summary>Same clear for local multiplayer game types that may RegisterScore.</summary>
    [HarmonyPatch(typeof(LocalMultiplayerGameTypeController), MethodType.Constructor,
        new System.Type[]
        {
            typeof(GameSetupData),
            typeof(AbstractGameMode),
            typeof(AbstractGameTypeFlowController)
        })]
    internal static class LocalMultiplayerGameTypeCtorPatch
    {
        private static void Postfix()
        {
            FallSpeedRuntime.ReleasePuzzleController();
            RunState.ClearEdited();
            RunState.PassInputThrough = false;
            EditorSession.ForceClose();
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[patch] LocalMultiplayerGTC ctor — EditedRun cleared");
        }
    }
}
