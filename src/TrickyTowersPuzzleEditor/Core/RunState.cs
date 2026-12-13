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

        /// <summary>One-shot on-screen message when no session UI is available (e.g. failed open).</summary>
        public static string PendingBanner;

        public static void ResetForNewController()
        {
            EditedRunGate.Clear();
            PassInputThrough = false;
            PendingBanner = null;
            Editor.EditorSession.ForceClose();
        }

        public static void MarkEdited()
        {
            EditedRunGate.Mark();
        }

        public static void ClearEdited()
        {
            EditedRunGate.Clear();
        }
    }
}
