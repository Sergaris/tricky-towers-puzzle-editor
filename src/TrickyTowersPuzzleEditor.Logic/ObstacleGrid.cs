using System;
using System.Collections.Generic;

namespace TrickyTowersPuzzleEditor.Logic
{
    /// <summary>
    /// Owner of the obstacle grid domain (SPEC): half-integer columns and whole rows.
    /// </summary>
    public static class ObstacleGrid
    {
        public const int MaxBlocksPerLevel = 4;
        public const float HalfCell = 0.5f;
        public const float OverlapBoxSize = 0.9f;

        /// <summary>Vanilla columns: ±0.5 … ±6.5 (14 values).</summary>
        public static readonly float[] Columns = new float[]
        {
            -6.5f, -5.5f, -4.5f, -3.5f, -2.5f, -1.5f, -0.5f,
            0.5f, 1.5f, 2.5f, 3.5f, 4.5f, 5.5f, 6.5f
        };

        public static int ComputeRowMin(float towerHeight)
        {
            return CeilToInt(towerHeight) + 1;
        }

        public static int ComputeRowMax(float targetHeight, float cameraOffset)
        {
            return FloorToInt(targetHeight - cameraOffset);
        }

        /// <summary>
        /// Extended area may go down to floor row 1 when ExtendedArea is on (SPEC optional).
        /// </summary>
        public static int EffectiveRowMin(int rowMin, bool extendedArea)
        {
            if (!extendedArea) return rowMin;
            return Math.Min(rowMin, 1);
        }

        public static float SnapX(float worldX)
        {
            float best = Columns[0];
            float bestDist = Abs(worldX - best);
            for (int i = 1; i < Columns.Length; i++)
            {
                float d = Abs(worldX - Columns[i]);
                if (d < bestDist)
                {
                    bestDist = d;
                    best = Columns[i];
                }
            }
            return best;
        }

        public static int SnapY(float worldY, int rowMin, int rowMax)
        {
            int y = RoundToInt(worldY);
            if (rowMax < rowMin) return rowMin;
            if (y < rowMin) return rowMin;
            if (y > rowMax) return rowMax;
            return y;
        }

        public static bool IsValidColumn(float x)
        {
            for (int i = 0; i < Columns.Length; i++)
            {
                if (Abs(Columns[i] - x) < 0.001f) return true;
            }
            return false;
        }

        public static bool IsInsideDomain(float x, int y, int rowMin, int rowMax)
        {
            if (rowMax < rowMin) return false;
            if (y < rowMin || y > rowMax) return false;
            return IsValidColumn(x);
        }

        public static int CountDomainCells(int rowMin, int rowMax)
        {
            if (rowMax < rowMin) return 0;
            return Columns.Length * (rowMax - rowMin + 1);
        }

        public static void CollectDomainCells(int rowMin, int rowMax, List<GridCell> into)
        {
            into.Clear();
            if (rowMax < rowMin) return;
            for (int y = rowMin; y <= rowMax; y++)
            {
                for (int i = 0; i < Columns.Length; i++)
                    into.Add(new GridCell(Columns[i], y));
            }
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
