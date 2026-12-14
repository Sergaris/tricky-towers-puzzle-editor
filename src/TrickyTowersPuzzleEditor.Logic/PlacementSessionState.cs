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
        private readonly List<PlacedBlock> _placed = new List<PlacedBlock>(16);
        private readonly List<PlacedBlock> _undoStack = new List<PlacedBlock>(16);
        private GridSpec _grid;

        public EditorPhase Phase { get; private set; }
        public int Level { get; private set; }
        public int RowMin { get; private set; }
        public int RowMax { get; private set; }
        /// <summary>Vanilla rowMin (ceil(H)+1) — layouts store dy relative to this, not RowMin.</summary>
        public int VanillaRowMin { get; private set; }
        public int TargetCount { get; private set; }
        public int MaxPlaceable { get; private set; }
        public float CursorX { get; private set; }
        public int CursorY { get; private set; }
        public int Variant { get; private set; }
        public bool HintPanelVisible { get; set; }
        public string StatusMessage { get; set; }
        public GridSpec Grid { get { return _grid ?? GridSpec.Vanilla; } }

        public IList<PlacedBlock> Placed { get { return _placed; } }
        public int PlacedCount { get { return _placed.Count; } }
        public bool CanPlaceMore { get { return _placed.Count < MaxPlaceable; } }
        public bool IsFull { get { return _placed.Count >= MaxPlaceable && MaxPlaceable > 0; } }

        public PlacementSessionState()
        {
            Phase = EditorPhase.Closed;
            HintPanelVisible = true;
            Variant = 1;
            StatusMessage = string.Empty;
            _grid = GridSpec.Vanilla;
            TargetCount = ObstacleGrid.VanillaBlocksPerLevel;
        }

        public void Open(int level, int rowMin, int rowMax, int availableCellCount, int targetCount, GridSpec grid, int vanillaRowMin)
        {
            Level = level;
            RowMin = rowMin;
            RowMax = rowMax;
            VanillaRowMin = vanillaRowMin;
            _grid = grid ?? GridSpec.Vanilla;
            if (targetCount < 0) targetCount = 0;
            TargetCount = targetCount;
            MaxPlaceable = availableCellCount < targetCount ? availableCellCount : targetCount;
            _placed.Clear();
            _undoStack.Clear();
            Phase = EditorPhase.Placing;
            Variant = 1;
            StatusMessage = string.Empty;
            CursorX = 0.5f;
            CursorY = rowMin;
            // Prefer a column that exists in the grid
            if (_grid.Columns.Length > 0)
            {
                // centre-ish: first non-negative column
                CursorX = _grid.Columns[_grid.Columns.Length / 2];
            }
            if (MaxPlaceable == 0)
                Phase = EditorPhase.Confirm;
        }

        /// <summary>Back-compat overload used by older tests (vanilla 4, vanilla grid).</summary>
        public void Open(int level, int rowMin, int rowMax, int availableCellCount)
        {
            Open(level, rowMin, rowMax, availableCellCount, ObstacleGrid.VanillaBlocksPerLevel, GridSpec.Vanilla, rowMin);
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
            if (!ObstacleGrid.IsInsideDomain(CursorX, CursorY, RowMin, RowMax, Grid))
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

        /// <summary>
        /// Prefill from layout/replay. Cap shown blocks at TargetCount (extras ignored by caller banner).
        /// Invalid cells still shown so the player can fix them (no silent drop).
        /// </summary>
        public void Prefill(IList<PlacedBlock> blocks)
        {
            _placed.Clear();
            _undoStack.Clear();
            if (blocks == null) return;
            int cap = TargetCount > 0 ? TargetCount : ObstacleGrid.VanillaBlocksPerLevel;
            // Allow showing up to max(cap, MaxPlaceable) invalid extras? Spec: keep first N (= TargetCount).
            int n = blocks.Count;
            if (n > cap) n = cap;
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
            if (!ObstacleGrid.IsInsideDomain(CursorX, CursorY, RowMin, RowMax, Grid))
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
