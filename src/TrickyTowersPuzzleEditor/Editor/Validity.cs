using System.Collections.Generic;
using TrickyTowersPuzzleEditor.Logic;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Editor
{
    /// <summary>
    /// Physics overlap check for a candidate cell. Reuses a buffer — no per-frame alloc.
    /// Overlap centre is (x, y − 0.5) — matches HousePuzzleProPiece BoxCollider2D.
    /// </summary>
    internal static class Validity
    {
        private static readonly Collider2D[] OverlapBuffer = new Collider2D[16];
        private static readonly List<GridCell> DomainScratch = new List<GridCell>(512);

        /// <summary>Default size; overridden when ProbeOnly logs real prefab BoxCollider2D bounds.</summary>
        public static Vector2 OverlapSize = new Vector2(ObstacleGrid.OverlapBoxSize, ObstacleGrid.OverlapBoxSize);

        public static CellRejectReason Classify(PlacementSessionState state, GameObject worldContainer)
        {
            CellRejectReason basic = state.ClassifyWithoutPhysics();
            if (basic != CellRejectReason.None) return basic;
            if (IsOccupiedByTower(state.CursorX, state.CursorY, worldContainer))
                return CellRejectReason.OccupiedByTower;
            return CellRejectReason.None;
        }

        public static bool IsOccupiedByTower(float x, int y, GameObject worldContainer)
        {
            int mask = ~0;
            if (worldContainer != null)
                mask = 1 << worldContainer.layer;
            // The obstacle collider centre is at y − 0.5 of the cell, not at y (see SPEC).
            Vector2 center = new Vector2(x, y - 0.5f);
            int count = Physics2D.OverlapBoxNonAlloc(center, OverlapSize, 0f, OverlapBuffer, mask);
            return count > 0;
        }

        /// <summary>Count free cells; stop once stopAfter free cells found (0 = no early stop).</summary>
        public static int CountAvailableCells(int rowMin, int rowMax, GridSpec grid, GameObject worldContainer, int stopAfter)
        {
            ObstacleGrid.CollectDomainCells(rowMin, rowMax, grid ?? GridSpec.Vanilla, DomainScratch);
            int free = 0;
            for (int i = 0; i < DomainScratch.Count; i++)
            {
                GridCell c = DomainScratch[i];
                if (!IsOccupiedByTower(c.X, c.Y, worldContainer))
                {
                    free++;
                    if (stopAfter > 0 && free >= stopAfter)
                        return free;
                }
            }
            return free;
        }

        public static int CountAvailableCells(int rowMin, int rowMax, GameObject worldContainer)
        {
            return CountAvailableCells(rowMin, rowMax, GridSpec.Vanilla, worldContainer, 0);
        }

        public static string MessageFor(CellRejectReason reason)
        {
            switch (reason)
            {
                case CellRejectReason.OutsideDomain: return "Outside allowed area";
                case CellRejectReason.Duplicate: return "Already chosen";
                case CellRejectReason.OccupiedByTower: return "Cell occupied";
                case CellRejectReason.CapacityReached: return "Capacity reached";
                default: return string.Empty;
            }
        }
    }
}
