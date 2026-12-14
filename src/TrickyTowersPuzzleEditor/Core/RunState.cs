using TrickyTowersPuzzleEditor.Logic;

namespace TrickyTowersPuzzleEditor.Core
{
    /// <summary>
    /// Process-wide flags for the current Endless Puzzle run / open editor session.
    /// </summary>
    internal static class RunState
    {
        /// <summary>Logic-owned gate; Clear on Cleanup (after RegisterScore) and on new play-controller ctor.</summary>
        public static readonly EditedRunGate EditedRunGate = new EditedRunGate();

        public static bool EditedRun
        {
            get { return EditedRunGate.Active; }
        }

        /// <summary>True while an EditorSession is open (blocks game input).</summary>
        public static bool SessionOpen
        {
            get { return Editor.EditorSession.Current != null && !Editor.EditorSession.Current.IsClosed; }
        }

        /// <summary>When true, InputManager prefix lets vanilla handle input (pause menu path).</summary>
        public static bool PassInputThrough;

        /// <summary>When true, F2 local-lb panel is open under the cursor — block game/editor clicks.</summary>
        public static bool LocalLeaderboardBlocksInput;

        /// <summary>One-shot on-screen message when no session UI is available (e.g. failed open).</summary>
        public static string PendingBanner;

        /// <summary>Obstacles confirmed this edited run (for local scoreboard).</summary>
        public static int ObstaclesPlacedTotal;

        /// <summary>Highest editor level opened this run (1-based).</summary>
        public static int MaxLevelReached;

        /// <summary>Last local mod score recorded this finish (for game-over toast); null if none.</summary>
        public static LocalScoreEntry LastLocalRecord;

        /// <summary>Best score after last record (for toast).</summary>
        public static float LastLocalBest;

        /// <summary>True if LastLocalRecord is a new personal best.</summary>
        public static bool LastLocalIsNewBest;

        public static void ResetForNewController()
        {
            EditedRunGate.Clear();
            PassInputThrough = false;
            LocalLeaderboardBlocksInput = false;
            PendingBanner = null;
            ObstaclesPlacedTotal = 0;
            MaxLevelReached = 0;
            LastLocalRecord = null;
            LastLocalBest = 0f;
            LastLocalIsNewBest = false;
            Editor.EditorSession.ForceClose();
        }

        public static void MarkEdited()
        {
            EditedRunGate.Mark();
        }

        public static void ClearEdited()
        {
            EditedRunGate.Clear();
            // Keep LastLocal* until next ctor so game-over HUD can show the toast briefly after Cleanup.
            ObstaclesPlacedTotal = 0;
            MaxLevelReached = 0;
        }

        public static void NoteLevel(int level)
        {
            if (level > MaxLevelReached) MaxLevelReached = level;
        }

        public static void NoteObstaclesPlaced(int count)
        {
            if (count > 0) ObstaclesPlacedTotal += count;
        }
    }
}
