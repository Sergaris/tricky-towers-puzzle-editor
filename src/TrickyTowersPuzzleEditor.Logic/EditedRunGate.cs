namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Owner of the edited-run leaderboard skip flag lifecycle (SPEC §3).
    /// Mark on first editor use or non-vanilla fall-speed factor; Clear on Endless Puzzle Cleanup
    /// (after RegisterScore) and on new ctor.
    /// </summary>
    public sealed class EditedRunGate
    {
        public bool Active { get; private set; }

        /// <summary>Dedupe "skipped RegisterScore" log — game may call RegisterScore multiple times per finish.</summary>
        public bool SkipLogged { get; private set; }

        public void Mark()
        {
            Active = true;
        }

        public void Clear()
        {
            Active = false;
            SkipLogged = false;
        }

        public bool ShouldSkipRegisterScore()
        {
            return Active;
        }

        /// <summary>Returns true the first time a skip should be logged this edited run.</summary>
        public bool TryConsumeSkipLog()
        {
            if (!Active) return false;
            if (SkipLogged) return false;
            SkipLogged = true;
            return true;
        }

        /// <summary>True when FallSpeedAccelerationFactor should mark the run as edited (≠ 1).</summary>
        public static bool ShouldMarkForSpeed(float factor)
        {
            float f = FallSpeed.ClampFactor(factor);
            float d = f - 1f;
            if (d < 0f) d = -d;
            return d > 1e-4f;
        }
    }
}
