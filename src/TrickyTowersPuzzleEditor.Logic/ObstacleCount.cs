namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Obstacles per level-up: N = 4 + floor((level−1)/everyN), capped.
    /// everyN = 0 → always 4 (off).
    /// </summary>
    public static class ObstacleCount
    {
        public const int DefaultEveryN = 3;
        public const int DefaultCap = 12;
        public const int MinCap = 4;
        public const int MaxCap = 40;
        public const int MaxEveryN = 50;

        public static int ClampEveryN(int everyN)
        {
            if (everyN < 0) return 0;
            if (everyN > MaxEveryN) return MaxEveryN;
            return everyN;
        }

        public static int ClampCap(int cap)
        {
            if (cap < MinCap) return MinCap;
            if (cap > MaxCap) return MaxCap;
            return cap;
        }

        public static int ForLevel(int level, int everyN, int cap)
        {
            everyN = ClampEveryN(everyN);
            cap = ClampCap(cap);
            if (everyN == 0) return ObstacleGrid.VanillaBlocksPerLevel;
            if (level <= 0) level = 1;
            // Avoid overflow: level is tiny in practice; still guard.
            int extra = (level - 1) / everyN;
            if (extra < 0) extra = 0;
            int n = ObstacleGrid.VanillaBlocksPerLevel + extra;
            if (n > cap) n = cap;
            if (n < ObstacleGrid.VanillaBlocksPerLevel) n = ObstacleGrid.VanillaBlocksPerLevel;
            return n;
        }
    }
}
