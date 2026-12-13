namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Owner of the edited-run leaderboard skip flag lifecycle (SPEC §3).
    /// Mark on first editor use; Clear on Endless Puzzle Cleanup (after RegisterScore) and on new ctor.
    /// </summary>
    public sealed class EditedRunGate
    {
        public bool Active { get; private set; }

        public void Mark()
        {
            Active = true;
        }

        public void Clear()
        {
            Active = false;
        }

        /// <summary>Skip RegisterScore only while the flag is active (Puzzle finish runs before Cleanup).</summary>
        public bool ShouldSkipRegisterScore()
        {
            return Active;
        }
    }
}
