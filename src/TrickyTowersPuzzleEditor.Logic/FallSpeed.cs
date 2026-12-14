namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Scales only the tower-height increase of vanilla fall speed.
    /// v' = start + (v − start) · f; fast-drop is untouched (separate BrickControl path).
    /// </summary>
    public static class FallSpeed
    {
        public const float DefaultFactor = 0.7f;
        public const float MinFactor = 0.1f;
        public const float MaxFactor = 1.0f;
        public const float DefaultStartSpeed = 2f;

        public static float ClampFactor(float factor)
        {
            if (float.IsNaN(factor) || float.IsInfinity(factor)) return DefaultFactor;
            if (factor < MinFactor) return MinFactor;
            if (factor > MaxFactor) return MaxFactor;
            return factor;
        }

        /// <summary>Apply acceleration factor to a vanilla DropSpeedController.Update result.</summary>
        public static float Scale(float vanillaSpeed, float startSpeed, float factor)
        {
            float f = ClampFactor(factor);
            if (vanillaSpeed <= startSpeed) return vanillaSpeed;
            return startSpeed + (vanillaSpeed - startSpeed) * f;
        }
    }
}
