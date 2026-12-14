using System.Collections.Generic;
using TrickyTowersPuzzleEditor.Core;
using TrickyTowersPuzzleEditor.Layouts;
using TrickyTowersPuzzleEditor.Logic;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Editor
{
    /// <summary>
    /// One level-up placement session: owns PlacementSessionState, wires confirm → vanilla spawn effects.
    /// </summary>
    internal sealed class EditorSession
    {
        public static EditorSession Current { get; private set; }

        public EndlessPuzzleGameModePlayController Controller { get; private set; }
        public PlacementSessionState State { get; private set; }
        public bool IsClosed
        {
            get { return State == null || State.Phase == EditorPhase.Closed; }
        }

        private GameObject _worldContainer;
        private AbstractGameController _player;
        private LayoutDocument _recordingDoc;
        private bool _replayPrefillInvalid;
        private string _banner;

        public string Banner
        {
            get { return _banner; }
        }

        public static void ForceClose()
        {
            if (Current != null) Current.CloseInternal(false);
        }

        public static bool TryOpen(EndlessPuzzleGameModePlayController ctl)
        {
            if (Current != null && !Current.IsClosed)
            {
                Plugin.Log.LogWarning("[editor] session already open; ignoring duplicate open");
                return false;
            }

            DataModelInt zapped = ControllerAccess.BricksZapped(ctl);
            if (zapped != null && zapped.value != 0)
                return false;

            float towerH, targetH, camOff;
            if (!ControllerAccess.TryReadHeights(ctl, out towerH, out targetH, out camOff))
            {
                Plugin.Log.LogError("[editor] cannot read height models; aborting open (vanilla would run)");
                return false;
            }

            int level = ControllerAccess.Level(ctl);
            int rowMinVanilla = ObstacleGrid.ComputeRowMin(towerH);
            int rowMax = ObstacleGrid.ComputeRowMax(targetH, camOff);
            float bottomEdge = ControllerAccess.ReadCameraBottomEdge(ctl, towerH);
            int rowMin = ObstacleGrid.EffectiveRowMin(rowMinVanilla, Plugin.UseLowerPlacement, bottomEdge);

            GridSpec grid = Plugin.CurrentGrid();
            int targetCount = Plugin.CurrentTargetObstacles(level);

            GameObject world = ControllerAccess.GameWorldContainer(ctl);
            var controllers = ControllerAccess.GameControllers(ctl);
            AbstractGameController player = (controllers != null && controllers.Count > 0) ? controllers[0] : null;

            int free = Validity.CountAvailableCells(rowMin, rowMax, grid, world, targetCount);
            var session = new EditorSession();
            session.Controller = ctl;
            session._worldContainer = world;
            session._player = player;
            session.State = new PlacementSessionState();
            session.State.Open(level, rowMin, rowMax, free, targetCount, grid, rowMinVanilla);

            RunState.MarkEdited();
            RunState.NoteLevel(level);
            Current = session;
            EditorBehaviour.EnsureExists().Bind(session);

            session.ApplyModePrefill(rowMinVanilla);
            // Always log once per open so LowerPlacement is unambiguous in-game (round-10).
            Plugin.Log.LogInfo(string.Format(
                "[editor] open level={0} rows {1}..{2} worldY (V={3} lower={4}) H={5:F2} cameraBottom={6:F2} free≥{7} target={8} maxPlaceable={9} cols={10} mode={11}",
                session.State.Level, rowMin, rowMax, rowMinVanilla, Plugin.UseLowerPlacement,
                towerH, bottomEdge, free, targetCount,
                session.State.MaxPlaceable, grid.Columns.Length, Plugin.Mode.Value));
            return true;
        }

        private void ApplyModePrefill(int rowMinVanilla)
        {
            EditorMode mode = Plugin.ParseMode();
            if (mode == EditorMode.Live) return;

            string err;
            bool missingFile;
            LayoutDocument doc = LayoutStore.TryLoad(Plugin.LayoutName.Value, out err, out missingFile);

            if (mode == EditorMode.LiveRecord)
            {
                // M7: missing file on first record = empty document, no warning.
                _recordingDoc = doc ?? new LayoutDocument();
                if (doc == null && !missingFile && err != null)
                {
                    _banner = "Layout load failed — recording fresh. " + err;
                    Plugin.Log.LogWarning("[editor] " + _banner);
                }
                return;
            }

            if (doc == null)
            {
                _banner = "Layout load failed — Live placement (no randomness). " + (err ?? "");
                Plugin.Log.LogWarning("[editor] " + _banner);
                return;
            }

            // Replay — dy relative to VANILLA rowMin, not effective L.
            LayoutLevel entry = doc.FindLevel(State.Level);
            if (entry == null)
            {
                _banner = "No saved blocks for level " + State.Level + " — place manually.";
                return;
            }

            List<PlacedBlock> prefilled = LayoutConverter.ToPlaced(entry, rowMinVanilla);
            _replayPrefillInvalid = false;
            for (int i = 0; i < prefilled.Count; i++)
            {
                PlacedBlock b = prefilled[i];
                // Outside MaxAbsX / domain stays invalid (red) — never clamp silently.
                bool ok = ObstacleGrid.IsInsideDomain(b.X, b.Y, State.RowMin, State.RowMax, State.Grid)
                          && !Validity.IsOccupiedByTower(b.X, b.Y, _worldContainer);
                if (!ok) _replayPrefillInvalid = true;
            }
            State.Prefill(prefilled);
            if (_replayPrefillInvalid)
            {
                _banner = "Saved layout has invalid cells — fix them (no randomness).";
                State.ContinuePlacing();
            }
            else if (Plugin.ReplayAutoConfirm.Value && (State.IsFull || State.MaxPlaceable == 0))
            {
                ConfirmAndSpawn();
            }
        }

        public GameObject WorldContainer
        {
            get { return _worldContainer; }
        }

        public AbstractGameController Player
        {
            get { return _player; }
        }

        public void ConfirmAndSpawn()
        {
            if (IsClosed) return;

            IList<PlacedBlock> check = State.Placed;
            for (int i = 0; i < check.Count; i++)
            {
                PlacedBlock b = check[i];
                if (!ObstacleGrid.IsInsideDomain(b.X, b.Y, State.RowMin, State.RowMax, State.Grid)
                    || Validity.IsOccupiedByTower(b.X, b.Y, _worldContainer))
                {
                    _banner = "Fix invalid cells before confirm (no randomness).";
                    State.ContinuePlacing();
                    return;
                }
            }
            if (State.PlacedCount < State.MaxPlaceable)
            {
                _banner = "Place all available blocks first (" + State.PlacedCount + "/" + State.MaxPlaceable + ").";
                State.ContinuePlacing();
                return;
            }

            EndlessPuzzleGameModePlayController ctl = Controller;
            EffectRunner runner = ControllerAccess.EffectRunner(ctl);
            Tower tower = ControllerAccess.Tower(ctl);
            GameObject world = ControllerAccess.GameWorldContainer(ctl);
            DelegateEffect endFlow = ControllerAccess.EndFlowEffect(ctl);
            var controllers = ControllerAccess.GameControllers(ctl);
            AbstractGameController player = (controllers != null && controllers.Count > 0) ? controllers[0] : null;

            if (runner == null || endFlow == null || player == null || tower == null || world == null)
            {
                Plugin.Log.LogError("[editor] confirm missing controller fields; cannot spawn — closing to avoid soft-lock requires quit");
                _banner = "Internal error: cannot enqueue spawn. Use pause menu → Quit.";
                return;
            }

            IList<PlacedBlock> blocks = State.Placed;
            for (int i = 0; i < blocks.Count; i++)
            {
                Vector3 pos = new Vector3(blocks[i].X, blocks[i].Y, 0f);
                runner.AddEffect(new DelayEffect(0.1f));
                string audio = AudioName.SPAWN_PUZZLE_BLOCK_ + UnityEngine.Random.Range(1, 4);
                runner.AddEffect(new LocalAudioEffect(audio, 1f, 0f, 1f, false, false, false));
                runner.AddEffect(new SpawnFixedPuzzleObstacleEffect(player, tower, world, pos, blocks[i].Variant));
            }
            runner.AddEffect(new DelayEffect(0.3f));
            runner.AddEffect(endFlow);

            RunState.NoteObstaclesPlaced(blocks.Count);
            RecordIfNeeded();
            for (int i = 0; i < blocks.Count; i++)
            {
                Plugin.Log.LogInfo(string.Format(
                    "[editor] placed cell[{0}] x={1:0.##} y={2} (rowMin={3} V={4})",
                    i, blocks[i].X, blocks[i].Y, State.RowMin, State.VanillaRowMin));
            }
            Plugin.Log.LogInfo("[editor] confirmed " + blocks.Count + " blocks; fixed-variant effects enqueued");
            CloseInternal(true);
        }

        private void RecordIfNeeded()
        {
            if (Plugin.ParseMode() != EditorMode.LiveRecord) return;
            if (_recordingDoc == null)
                _recordingDoc = new LayoutDocument();
            // dy vs VANILLA rowMin
            LayoutLevel entry = LayoutConverter.FromPlaced(State.Level, State.VanillaRowMin, State.Placed);
            _recordingDoc.UpsertLevel(entry);
            string err;
            LayoutStore.TrySave(Plugin.LayoutName.Value, _recordingDoc, out err);
        }

        public void CloseInternal(bool afterConfirm)
        {
            State.Close();
            RunState.PassInputThrough = false;
            if (Current == this) Current = null;
            EditorBehaviour.NotifySessionClosed();
        }
    }
}
