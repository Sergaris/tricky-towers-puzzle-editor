using System.Collections.Generic;

namespace TrickyTowersPuzzleEditor.Logic
{
    public enum EditorPhase
    {
        Placing,
        Confirm,
        Menu,
        PassingInputToPause,
        Closed
    }

    public enum CellRejectReason
    {
        None,
        OutsideDomain,
        Duplicate,
        OccupiedByTower,
        CapacityReached
    }

    /// <summary>
    /// Owner of place/undo/confirm state for one level-up editor session (no Unity deps).
    /// </summary>
    public sealed class PlacementSessionState
    {
        private readonly List<PlacedBlock> _placed = new List<PlacedBlock>(ObstacleGrid.MaxBlocksPerLevel);
        private readonly List<PlacedBlock> _undoStack = new List<PlacedBlock>(ObstacleGrid.MaxBlocksPerLevel);

        public EditorPhase Phase { get; private set; }
        public int Level { get; private set; }
        public int RowMin { get; private set; }
        public int RowMax { get; private set; }
        public int MaxPlaceable { get; private set; }
        public float CursorX { get; private set; }
        public int CursorY { get; private set; }
        public int Variant { get; private set; }
        public bool HintPanelVisible { get; set; }
        public string StatusMessage { get; set; }

        public IList<PlacedBlock> Placed
        {
            get { return _placed; }
        }

        public int PlacedCount
        {
            get { return _placed.Count; }
        }

        public bool CanPlaceMore
        {
            get { return _placed.Count < MaxPlaceable; }
        }

        public bool IsFull
        {
            get { return _placed.Count >= MaxPlaceable && MaxPlaceable > 0; }
        }

        public PlacementSessionState()
        {
            Phase = EditorPhase.Closed;
            HintPanelVisible = true;
            Variant = 1;
            StatusMessage = string.Empty;
        }

        public void Open(int level, int rowMin, int rowMax, int availableCellCount)
        {
            Level = level;
            RowMin = rowMin;
            RowMax = rowMax;
            MaxPlaceable = availableCellCount < ObstacleGrid.MaxBlocksPerLevel
                ? availableCellCount
                : ObstacleGrid.MaxBlocksPerLevel;
            _placed.Clear();
            _undoStack.Clear();
            Phase = EditorPhase.Placing;
            Variant = 1;
            StatusMessage = string.Empty;
            if (rowMax >= rowMin)
            {
                CursorX = 0.5f;
                CursorY = rowMin;
            }
            else
            {
                CursorX = 0.5f;
                CursorY = rowMin;
            }
            if (MaxPlaceable == 0)
                Phase = EditorPhase.Confirm;
        }

        public void Close()
        {
            Phase = EditorPhase.Closed;
            _placed.Clear();
            _undoStack.Clear();
            StatusMessage = string.Empty;
        }

        public void SetCursor(float snappedX, int snappedY)
        {
            CursorX = snappedX;
            CursorY = snappedY;
        }

        public void CycleVariant(int delta)
        {
            int next = Variant + delta;
            if (next < 1) next = 11;
            if (next > 11) next = 1;
            Variant = next;
        }

        public void SetVariant(int variant)
        {
            if (variant < 1) variant = 1;
            if (variant > 11) variant = 11;
            Variant = variant;
        }

        public bool TryPlace(CellRejectReason physicsReason, out CellRejectReason reason)
        {
            reason = CellRejectReason.None;
            if (Phase != EditorPhase.Placing)
            {
                reason = CellRejectReason.CapacityReached;
                return false;
            }
            if (!CanPlaceMore)
            {
                reason = CellRejectReason.CapacityReached;
                return false;
            }
            if (!ObstacleGrid.IsInsideDomain(CursorX, CursorY, RowMin, RowMax))
            {
                reason = CellRejectReason.OutsideDomain;
                return false;
            }
            if (ContainsCell(CursorX, CursorY))
            {
                reason = CellRejectReason.Duplicate;
                return false;
            }
            if (physicsReason == CellRejectReason.OccupiedByTower)
            {
                reason = CellRejectReason.OccupiedByTower;
                return false;
            }
            var block = new PlacedBlock(CursorX, CursorY, Variant);
            _placed.Add(block);
            _undoStack.Add(block);
            StatusMessage = string.Empty;
            if (IsFull)
                Phase = EditorPhase.Confirm;
            return true;
        }

        public bool TryUndo()
        {
            if (_placed.Count == 0) return false;
            if (Phase == EditorPhase.Confirm)
                Phase = EditorPhase.Placing;
            if (Phase == EditorPhase.Menu)
                Phase = EditorPhase.Placing;
            int last = _placed.Count - 1;
            _placed.RemoveAt(last);
            if (_undoStack.Count > 0)
                _undoStack.RemoveAt(_undoStack.Count - 1);
            StatusMessage = string.Empty;
            return true;
        }

        public void ClearAll()
        {
            _placed.Clear();
            _undoStack.Clear();
            if (MaxPlaceable == 0)
                Phase = EditorPhase.Confirm;
            else
                Phase = EditorPhase.Placing;
            StatusMessage = string.Empty;
        }

        public void OpenMenu()
        {
            if (Phase == EditorPhase.Closed) return;
            Phase = EditorPhase.Menu;
        }

        public void ContinuePlacing()
        {
            if (MaxPlaceable == 0 || IsFull)
                Phase = EditorPhase.Confirm;
            else
                Phase = EditorPhase.Placing;
        }

        /// <summary>
        /// Leave Confirm/Menu back to Placing even when the set is full (M2: Esc/B = back).
        /// </summary>
        public void BackFromConfirm()
        {
            if (Phase == EditorPhase.Closed) return;
            if (MaxPlaceable == 0)
            {
                Phase = EditorPhase.Confirm;
                return;
            }
            Phase = EditorPhase.Placing;
        }

        /// <summary>From Placing with a full set, re-enter the confirm prompt.</summary>
        public void EnterConfirmIfFull()
        {
            if (IsFull || MaxPlaceable == 0)
                Phase = EditorPhase.Confirm;
        }

        public void BeginPassInputToPause()
        {
            Phase = EditorPhase.PassingInputToPause;
        }

        public void EndPassInputToPause()
        {
            ContinuePlacing();
        }

        public void Prefill(IList<PlacedBlock> blocks)
        {
            _placed.Clear();
            _undoStack.Clear();
            if (blocks == null) return;
            // Cap at MaxBlocksPerLevel (not MaxPlaceable) so invalid replay cells can still be shown in red.
            int n = blocks.Count;
            if (n > ObstacleGrid.MaxBlocksPerLevel) n = ObstacleGrid.MaxBlocksPerLevel;
            for (int i = 0; i < n; i++)
            {
                _placed.Add(blocks[i]);
                _undoStack.Add(blocks[i]);
            }
            if (MaxPlaceable == 0)
                Phase = EditorPhase.Confirm;
            else if (_placed.Count >= MaxPlaceable)
                Phase = EditorPhase.Confirm;
            else
                Phase = EditorPhase.Placing;
        }

        public bool ContainsCell(float x, int y)
        {
            for (int i = 0; i < _placed.Count; i++)
            {
                if (_placed[i].EqualsCell(x, y)) return true;
            }
            return false;
        }

        public CellRejectReason ClassifyWithoutPhysics()
        {
            if (!CanPlaceMore) return CellRejectReason.CapacityReached;
            if (!ObstacleGrid.IsInsideDomain(CursorX, CursorY, RowMin, RowMax))
                return CellRejectReason.OutsideDomain;
            if (ContainsCell(CursorX, CursorY)) return CellRejectReason.Duplicate;
            return CellRejectReason.None;
        }
    }

    public struct PlacedBlock
    {
        public float X;
        public int Y;
        public int Variant;

        public PlacedBlock(float x, int y, int variant)
        {
            X = x;
            Y = y;
            Variant = variant;
        }

        public bool EqualsCell(float x, int y)
        {
            float dx = X - x;
            if (dx < 0f) dx = -dx;
            return dx < 0.001f && Y == y;
        }

        public int DyFromRowMin(int rowMin)
        {
            return Y - rowMin;
        }
    }
}
