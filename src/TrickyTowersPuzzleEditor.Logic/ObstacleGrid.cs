using System;
using System.Collections.Generic;

namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Immutable half-integer column set for one editor session.
    /// Built from MaxAbsX; M = Floor(clamp) + 0.5. M = 6.5 → 14 columns (v0.1.5).
    /// </summary>
    public sealed class GridSpec
    {
        public const float DefaultMaxAbsX = 18.5f;
        public const float MinMaxAbsX = 6.5f;
        public const float CapMaxAbsX = 20.5f;

        public float MaxAbsX { get; private set; }
        public float[] Columns { get; private set; }

        private GridSpec(float maxAbsX, float[] columns)
        {
            MaxAbsX = maxAbsX;
            Columns = columns;
        }

        public static GridSpec FromMaxAbsX(float raw)
        {
            float m = ObstacleGrid.NormalizeMaxAbsX(raw);
            return new GridSpec(m, ObstacleGrid.BuildColumns(m));
        }

        /// <summary>v0.1.5 default: ±6.5 → 14 columns.</summary>
        public static GridSpec Vanilla
        {
            get { return FromMaxAbsX(6.5f); }
        }
    }

    /// <summary>
    /// Owner of the obstacle grid domain (SPEC): columns, rows, snap, domain.
    /// </summary>
    public static class ObstacleGrid
    {
        /// <summary>Vanilla obstacle count per level-up.</summary>
        public const int VanillaBlocksPerLevel = 4;

        [Obsolete("Use VanillaBlocksPerLevel or session target count")]
        public const int MaxBlocksPerLevel = 4;

        public const float HalfCell = 0.5f;
        public const float OverlapBoxSize = 0.9f;

        /// <summary>Back-compat: v0.1.5 fourteen columns (±6.5). Prefer session <see cref="GridSpec"/>.</summary>
        public static readonly float[] Columns = BuildColumns(6.5f);

        /// <summary>Normalise config MaxAbsX to half-integer M in [6.5, 20.5].</summary>
        public static float NormalizeMaxAbsX(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return GridSpec.DefaultMaxAbsX;
            float clamped = value;
            if (clamped < GridSpec.MinMaxAbsX) clamped = GridSpec.MinMaxAbsX;
            if (clamped > GridSpec.CapMaxAbsX) clamped = GridSpec.CapMaxAbsX;
            return FloorToInt(clamped) + 0.5f;
        }

        public static float[] BuildColumns(float maxAbsX)
        {
            float m = NormalizeMaxAbsX(maxAbsX);
            // Columns: -M … -0.5, +0.5 … +M (no 0). Count = 2*(M+0.5).
            int halfCount = FloorToInt(m + 0.5f);
            var cols = new float[halfCount * 2];
            int idx = 0;
            for (int i = halfCount; i >= 1; i--)
                cols[idx++] = -(i - 0.5f);
            for (int i = 1; i <= halfCount; i++)
                cols[idx++] = i - 0.5f;
            return cols;
        }

        public static int ComputeRowMin(float towerHeight)
        {
            return CeilToInt(towerHeight) + 1;
        }

        public static int ComputeRowMax(float targetHeight, float cameraOffset)
        {
            return FloorToInt(targetHeight - cameraOffset);
        }

        /// <summary>
        /// Effective lower row bound.
        /// L = lowerPlacement ? Min(V, Max(1, ceil(cameraBottomEdge)+1)) : V.
        /// cameraBottomEdgeFallbackRows used when camera unreadable (typical: V − 20).
        /// </summary>
        public static int EffectiveRowMin(int vanillaRowMin, bool lowerPlacement, float cameraBottomEdge)
        {
            if (!lowerPlacement) return vanillaRowMin;
            int visible = CeilToInt(cameraBottomEdge) + 1;
            if (visible < 1) visible = 1;
            int L = vanillaRowMin < visible ? vanillaRowMin : visible;
            if (L < 1) L = 1;
            if (L > vanillaRowMin) L = vanillaRowMin;
            return L;
        }

        /// <summary>Legacy ExtendedArea: lower to floor row 1. Prefer EffectiveRowMin with camera.</summary>
        public static int EffectiveRowMin(int rowMin, bool extendedArea)
        {
            if (!extendedArea) return rowMin;
            // Approximate "lower as much as possible" without camera: floor at 1.
            return EffectiveRowMin(rowMin, true, -1000f);
        }

        public static float SnapX(float worldX, GridSpec grid)
        {
            float[] cols = grid.Columns;
            float best = cols[0];
            float bestDist = Abs(worldX - best);
            for (int i = 1; i < cols.Length; i++)
            {
                float d = Abs(worldX - cols[i]);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = cols[i];
                }
            }
            // Clamp to ±M (nearest column already within set).
            return best;
        }

        public static float SnapX(float worldX)
        {
            return SnapX(worldX, GridSpec.Vanilla);
        }

        public static int SnapY(float worldY, int rowMin, int rowMax)
        {
            int y = RoundToInt(worldY);
            if (rowMax < rowMin) return rowMin;
            if (y < rowMin) return rowMin;
            if (y > rowMax) return rowMax;
            return y;
        }

        public static bool IsValidColumn(float x, GridSpec grid)
        {
            if (float.IsNaN(x) || float.IsInfinity(x)) return false;
            float[] cols = grid.Columns;
            for (int i = 0; i < cols.Length; i++)
            {
                if (Abs(cols[i] - x) < 0.001f) return true;
            }
            return false;
        }

        public static bool IsValidColumn(float x)
        {
            return IsValidColumn(x, GridSpec.Vanilla);
        }

        public static bool IsInsideDomain(float x, int y, int rowMin, int rowMax, GridSpec grid)
        {
            if (rowMax < rowMin) return false;
            if (y < rowMin || y > rowMax) return false;
            return IsValidColumn(x, grid);
        }

        public static bool IsInsideDomain(float x, int y, int rowMin, int rowMax)
        {
            return IsInsideDomain(x, y, rowMin, rowMax, GridSpec.Vanilla);
        }

        public static int CountDomainCells(int rowMin, int rowMax, GridSpec grid)
        {
            if (rowMax < rowMin) return 0;
            return grid.Columns.Length * (rowMax - rowMin + 1);
        }

        public static int CountDomainCells(int rowMin, int rowMax)
        {
            return CountDomainCells(rowMin, rowMax, GridSpec.Vanilla);
        }

        public static void CollectDomainCells(int rowMin, int rowMax, GridSpec grid, List<GridCell> into)
        {
            into.Clear();
            if (rowMax < rowMin) return;
            float[] cols = grid.Columns;
            for (int y = rowMin; y <= rowMax; y++)
            {
                for (int i = 0; i < cols.Length; i++)
                    into.Add(new GridCell(cols[i], y));
            }
        }

        public static void CollectDomainCells(int rowMin, int rowMax, List<GridCell> into)
        {
            CollectDomainCells(rowMin, rowMax, GridSpec.Vanilla, into);
        }

        public static int CeilToInt(float f)
        {
            int i = (int)f;
            if (f > 0f && f != i) return i + 1;
            return i;
        }

        public static int FloorToInt(float f)
        {
            int i = (int)f;
            if (f < 0f && f != i) return i - 1;
            return i;
        }

        public static int RoundToInt(float f)
        {
            return (int)(f >= 0f ? f + 0.5f : f - 0.5f);
        }

        private static float Abs(float v)
        {
            return v < 0f ? -v : v;
        }
    }

    public struct GridCell : IEquatable<GridCell>
    {
        public float X;
        public int Y;

        public GridCell(float x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(GridCell other)
        {
            return Abs(X - other.X) < 0.001f && Y == other.Y;
        }

        public override bool Equals(object obj)
        {
            return obj is GridCell && Equals((GridCell)obj);
        }

        public override int GetHashCode()
        {
            return X.GetHashCode() * 397 ^ Y;
        }

        public override string ToString()
        {
            return "(" + X.ToString("0.0") + "," + Y + ")";
        }

        private static float Abs(float v)
        {
            return v < 0f ? -v : v;
        }
    }
}
