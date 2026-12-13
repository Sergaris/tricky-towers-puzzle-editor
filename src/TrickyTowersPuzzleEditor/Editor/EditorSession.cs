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

            int rowMinVanilla = ObstacleGrid.ComputeRowMin(towerH);
            int rowMax = ObstacleGrid.ComputeRowMax(targetH, camOff);
            int rowMin = ObstacleGrid.EffectiveRowMin(rowMinVanilla, Plugin.ExtendedArea.Value);

            GameObject world = ControllerAccess.GameWorldContainer(ctl);
            var controllers = ControllerAccess.GameControllers(ctl);
            AbstractGameController player = (controllers != null && controllers.Count > 0) ? controllers[0] : null;

            int free = Validity.CountAvailableCells(rowMin, rowMax, world);
            // When domain empty (vanilla NRE case), still open confirm-with-zero path.
            var session = new EditorSession();
            session.Controller = ctl;
            session._worldContainer = world;
            session._player = player;
            session.State = new PlacementSessionState();
            session.State.Open(ControllerAccess.Level(ctl), rowMin, rowMax, free);

            RunState.MarkEdited();
            Current = session;
            EditorBehaviour.EnsureExists().Bind(session);

            session.ApplyModePrefill(rowMinVanilla);
            if (Plugin.ProbeLogging.Value)
            {
                Plugin.Log.LogInfo(string.Format(
                    "[editor] open level={0} rows {1}..{2} free={3} maxPlaceable={4} mode={5}",
                    session.State.Level, rowMin, rowMax, free, session.State.MaxPlaceable, Plugin.Mode.Value));
            }
            return true;
        }

        private void ApplyModePrefill(int rowMinForDy)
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

            // Replay
            LayoutLevel entry = doc.FindLevel(State.Level);
            if (entry == null)
            {
                _banner = "No saved blocks for level " + State.Level + " — place manually.";
                return;
            }

            List<PlacedBlock> prefilled = LayoutConverter.ToPlaced(entry, State.RowMin);
            _replayPrefillInvalid = false;
            for (int i = 0; i < prefilled.Count; i++)
            {
                PlacedBlock b = prefilled[i];
                bool ok = ObstacleGrid.IsInsideDomain(b.X, b.Y, State.RowMin, State.RowMax)
                          && !Validity.IsOccupiedByTower(b.X, b.Y, _worldContainer);
                if (!ok) _replayPrefillInvalid = true;
            }
            // Prefill even invalid cells (SPEC: show in red; player must fix — no randomness).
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

            // Refuse confirm while any placed cell is invalid (replay prefill / tower moved).
            IList<PlacedBlock> check = State.Placed;
            for (int i = 0; i < check.Count; i++)
            {
                PlacedBlock b = check[i];
                if (!ObstacleGrid.IsInsideDomain(b.X, b.Y, State.RowMin, State.RowMax)
                    || Validity.IsOccupiedByTower(b.X, b.Y, _worldContainer))
                {
                    _banner = "Fix invalid cells before confirm (no randomness).";
                    State.ContinuePlacing();
                    return;
                }
            }
            if (State.MaxPlaceable > 0 && State.PlacedCount < State.MaxPlaceable && !State.IsFull)
            {
                // Allow fewer only when MaxPlaceable was reduced (few free cells); otherwise require full set.
                // MaxPlaceable already encodes available-cell cap from Open().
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
                // M3: spawn the chosen skin via fixed-variant effect (same TowerPiece / RequestWorldObject path).
                runner.AddEffect(new SpawnFixedPuzzleObstacleEffect(player, tower, world, pos, blocks[i].Variant));
            }
            runner.AddEffect(new DelayEffect(0.3f));
            runner.AddEffect(endFlow);

            RecordIfNeeded();
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[editor] confirmed " + blocks.Count + " blocks; fixed-variant effects enqueued");
            CloseInternal(true);
        }

        private void RecordIfNeeded()
        {
            if (Plugin.ParseMode() != EditorMode.LiveRecord) return;
            if (_recordingDoc == null)
                _recordingDoc = new LayoutDocument();
            LayoutLevel entry = LayoutConverter.FromPlaced(State.Level, State.RowMin, State.Placed);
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
