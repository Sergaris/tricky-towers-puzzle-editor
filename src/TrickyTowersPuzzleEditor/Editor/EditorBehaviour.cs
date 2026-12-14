using System.Collections.Generic;
using TrickyTowersPuzzleEditor.Core;
using TrickyTowersPuzzleEditor.LocalScore;
using TrickyTowersPuzzleEditor.Logic;
using UnityEngine;

namespace TrickyTowersPuzzleEditor.Editor
{
    /// <summary>
    /// DontDestroyOnLoad host: unscaled Update for input, OnGUI hint/menu/local-lb (SPEC).
    /// In-game UI untested in the real game.
    /// </summary>
    internal sealed class EditorBehaviour : MonoBehaviour
    {
        private static EditorBehaviour _instance;
        private EditorSession _session;
        private readonly InputReader _input = new InputReader();
        private readonly Ghost _ghost = new Ghost();
        private bool _aimWithMouse = true;
        private Vector3 _lastMouse;
        private bool _pauseMenuSeenEnabled;
        private float _bannerUntil;
        private bool _localLbVisible;
        private float _gameOverToastUntil;
        private Vector2 _lbScroll;
        private Rect _lbRect;
        private bool _lbRectValid;

        public static EditorBehaviour EnsureExists()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("TrickyTowersPuzzleEditor");
            Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<EditorBehaviour>();
            return _instance;
        }

        public void Bind(EditorSession session)
        {
            _session = session;
            _ghost.EnsureCursorForEditor();
            if (session.WorldContainer != null)
                _ghost.SetTowerLayer(session.WorldContainer.layer);
            _lastMouse = Input.mousePosition;
            _aimWithMouse = true;
            _pauseMenuSeenEnabled = false;
        }

        public static void NotifySessionClosed()
        {
            if (_instance == null) return;
            _instance._ghost.DestroyAll();
            _instance._ghost.RestoreCursor();
            _instance._session = null;
            _instance._pauseMenuSeenEnabled = false;
        }

        public static void NotifyLocalScoreRecorded()
        {
            EnsureExists();
            _instance._gameOverToastUntil = Time.realtimeSinceStartup + 8f;
        }

        public static void ShowTransientBanner(string message, float seconds)
        {
            EnsureExists();
            RunState.PendingBanner = message;
            _instance._bannerUntil = Time.realtimeSinceStartup + seconds;
        }

        private void Update()
        {
            if (!string.IsNullOrEmpty(RunState.PendingBanner)
                && Time.realtimeSinceStartup > _bannerUntil)
                RunState.PendingBanner = null;

            // F2 (configurable) toggles local leaderboard anywhere the host lives.
            try
            {
                KeyCode key = Plugin.LocalLeaderboardToggleKey != null
                    ? Plugin.LocalLeaderboardToggleKey.Value
                    : KeyCode.F2;
                if (Input.GetKeyDown(key))
                    _localLbVisible = !_localLbVisible;
            }
            catch { }

            // Consume clicks over the F2 panel so they do not reach the game/editor (round-9 nit).
            bool blockLb = _localLbVisible && _lbRectValid && IsGuiMouseOver(_lbRect);
            RunState.LocalLeaderboardBlocksInput = blockLb;

            if (_session == null || _session.IsClosed) return;

            float dt = Time.unscaledDeltaTime;
            PlacementSessionState state = _session.State;

            if (state.Phase == EditorPhase.PassingInputToPause)
            {
                UpdatePausePassThrough(state);
                return;
            }

            if (blockLb)
            {
                // Still refresh ghosts while panel is open, but do not aim/place from mouse.
                _ghost.HideGhost();
                _ghost.SyncPlacedMarkers(state.Placed, state.RowMin, state.RowMax, state.Grid, _session.WorldContainer);
                return;
            }

            Vector3 mouse = _input.MouseScreenPosition;
            if ((mouse - _lastMouse).sqrMagnitude > 0.01f)
            {
                _aimWithMouse = true;
                _lastMouse = mouse;
            }
            if (_aimWithMouse && state.Phase == EditorPhase.Placing)
                AimFromMouse(state);

            EditorAction action = _input.Poll(dt);
            HandleAction(action, state);

            if (state.Phase == EditorPhase.Placing)
            {
                CellRejectReason reason = Validity.Classify(state, _session.WorldContainer);
                state.StatusMessage = Validity.MessageFor(reason);
                _ghost.UpdateGhost(state.CursorX, state.CursorY, state.Variant, reason == CellRejectReason.None);
            }
            else
            {
                _ghost.HideGhost();
            }
            _ghost.SyncPlacedMarkers(state.Placed, state.RowMin, state.RowMax, state.Grid, _session.WorldContainer);
        }

        private void UpdatePausePassThrough(PlacementSessionState state)
        {
            bool pauseOn = GameTypeAccess.IsPauseMenuEnabled();
            if (pauseOn) _pauseMenuSeenEnabled = true;

            EditorAction action = _input.Poll(Time.unscaledDeltaTime);
            if (!_pauseMenuSeenEnabled
                && (action == EditorAction.OpenMenu || action == EditorAction.UndoOrBack))
            {
                ExitPausePassThrough(state);
                return;
            }

            if (_pauseMenuSeenEnabled && !pauseOn && Time.timeScale > 0.01f)
            {
                ExitPausePassThrough(state);
                return;
            }

            if (_pauseMenuSeenEnabled && !pauseOn && Time.timeScale >= 1f - 0.001f)
            {
                ExitPausePassThrough(state);
            }
        }

        private void ExitPausePassThrough(PlacementSessionState state)
        {
            RunState.PassInputThrough = false;
            _pauseMenuSeenEnabled = false;
            if (!GameTypeAccess.IsPauseMenuEnabled() && Time.timeScale < 0.01f)
                GameTypeAccess.EnsureTimeScaleRunning();
            state.EndPassInputToPause();
            _ghost.ShowCursorForEditor();
            if (_session != null && _session.WorldContainer != null)
                _ghost.SetTowerLayer(sessionWorldLayer());
            if (Plugin.ProbeLogging.Value)
                Plugin.Log.LogInfo("[editor] returned from game pause to placement");
        }

        private int sessionWorldLayer()
        {
            return _session.WorldContainer != null ? _session.WorldContainer.layer : 0;
        }

        private void AimFromMouse(PlacementSessionState state)
        {
            try
            {
                AbstractGameController player = _session.Player;
                if (player == null || player.zoomableCamera == null || player.zoomableCamera.camera == null)
                    return;
                Camera cam = player.zoomableCamera.camera;
                Vector3 sp = Input.mousePosition;
                sp.z = -cam.transform.position.z;
                Vector3 world = cam.ScreenToWorldPoint(sp);
                float x = ObstacleGrid.SnapX(world.x, state.Grid);
                int y = ObstacleGrid.SnapY(world.y, state.RowMin, state.RowMax);
                state.SetCursor(x, y);
            }
            catch (System.Exception)
            {
            }
        }

        private void HandleAction(EditorAction action, PlacementSessionState state)
        {
            // Menu digit hotkeys must run even when Poll returns None (Alpha1 is not an EditorAction).
            if (state.Phase == EditorPhase.Menu)
            {
                HandleMenuAction(action, state);
                return;
            }

            if (action == EditorAction.None) return;

            switch (action)
            {
                case EditorAction.ToggleHint:
                    state.HintPanelVisible = !state.HintPanelVisible;
                    break;
                case EditorAction.OpenMenu:
                    if (state.Phase == EditorPhase.Confirm)
                        state.BackFromConfirm();
                    else
                        state.OpenMenu();
                    break;
                case EditorAction.RotateNext:
                    if (state.Phase == EditorPhase.Placing) state.CycleVariant(1);
                    break;
                case EditorAction.RotatePrev:
                    if (state.Phase == EditorPhase.Placing) state.CycleVariant(-1);
                    break;
                case EditorAction.ClearAll:
                    if (state.Phase == EditorPhase.Placing) state.CycleVariant(-1);
                    break;
                case EditorAction.OpenGamePause:
                    if (state.Phase == EditorPhase.Placing) state.CycleVariant(1);
                    break;
                case EditorAction.UndoOrBack:
                    if (state.Phase == EditorPhase.Confirm)
                        state.BackFromConfirm();
                    else
                        state.TryUndo();
                    break;
                case EditorAction.PlaceOrConfirm:
                    if (state.Phase == EditorPhase.Confirm)
                        _session.ConfirmAndSpawn();
                    else if (state.Phase == EditorPhase.Placing)
                    {
                        if (state.IsFull)
                        {
                            state.EnterConfirmIfFull();
                            break;
                        }
                        CellRejectReason phys = Validity.Classify(state, _session.WorldContainer);
                        CellRejectReason reason;
                        if (!state.TryPlace(phys == CellRejectReason.OccupiedByTower
                                ? CellRejectReason.OccupiedByTower
                                : CellRejectReason.None, out reason))
                        {
                            state.StatusMessage = Validity.MessageFor(reason);
                        }
                    }
                    break;
                case EditorAction.MoveLeft:
                case EditorAction.MoveRight:
                case EditorAction.MoveUp:
                case EditorAction.MoveDown:
                    _aimWithMouse = false;
                    NudgeCursor(state, action);
                    break;
            }
        }

        private void HandleMenuAction(EditorAction action, PlacementSessionState state)
        {
            // Digits: top-row Alpha1..3 and keypad Keypad1..3 (round-10).
            bool dig1 = Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1);
            bool dig2 = Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2);
            bool dig3 = Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3);

            if (action == EditorAction.PlaceOrConfirm || dig1)
            {
                state.ContinuePlacing();
                return;
            }
            if (action == EditorAction.ClearAll || dig2)
            {
                state.ClearAll();
                return;
            }
            if (action == EditorAction.OpenGamePause || dig3)
            {
                BeginGamePause(state);
                return;
            }
            if (action == EditorAction.UndoOrBack || action == EditorAction.OpenMenu)
            {
                state.ContinuePlacing();
                return;
            }
            if (action == EditorAction.ToggleHint)
                state.HintPanelVisible = !state.HintPanelVisible;
        }

        private void BeginGamePause(PlacementSessionState state)
        {
            state.BeginPassInputToPause();
            RunState.PassInputThrough = true;
            _pauseMenuSeenEnabled = false;

            string id = null;
            try
            {
                if (_session != null && _session.Player != null)
                    id = _session.Player.id;
            }
            catch { }

            bool opened = GameTypeAccess.TryOpenPause(id);
            if (!opened)
            {
                state.StatusMessage = "Press Esc/Start for game pause (Quit/Retry)";
                if (Plugin.ProbeLogging.Value)
                    Plugin.Log.LogWarning("[editor] _PauseGame unavailable; waiting for vanilla PAUSE via pass-through");
            }
            else if (Plugin.ProbeLogging.Value)
            {
                Plugin.Log.LogInfo("[editor] opened game pause via _PauseGame");
            }
        }

        private static void NudgeCursor(PlacementSessionState state, EditorAction action)
        {
            float[] cols = state.Grid.Columns;
            float x = state.CursorX;
            int y = state.CursorY;
            int colIndex = 0;
            for (int i = 0; i < cols.Length; i++)
            {
                float d = cols[i] - x;
                if (d < 0f) d = -d;
                if (d < 0.001f) { colIndex = i; break; }
            }
            switch (action)
            {
                case EditorAction.MoveLeft:
                    if (colIndex > 0) colIndex--;
                    break;
                case EditorAction.MoveRight:
                    if (colIndex < cols.Length - 1) colIndex++;
                    break;
                case EditorAction.MoveUp:
                    y++;
                    break;
                case EditorAction.MoveDown:
                    y--;
                    break;
            }
            x = cols[colIndex];
            y = ObstacleGrid.SnapY(y, state.RowMin, state.RowMax);
            state.SetCursor(x, y);
        }

        private void OnGUI()
        {
            DrawPendingBanner();
            DrawGameOverToast();
            if (_localLbVisible)
                DrawLocalLeaderboard();

            if (_session == null || _session.IsClosed) return;
            PlacementSessionState state = _session.State;
            if (state.Phase == EditorPhase.PassingInputToPause)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.55f);
                GUI.Box(new Rect(12f, 60f, 420f, 50f), GUIContent.none);
                GUI.color = Color.white;
                GUI.Label(new Rect(20f, 68f, 400f, 40f),
                    "Game pause open — Resume returns to editor. Esc (if pause not up) also returns.");
                return;
            }

            if (!state.HintPanelVisible && state.Phase != EditorPhase.Menu && state.Phase != EditorPhase.Confirm)
                return;

            float x = 12f;
            float y = 12f;
            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.Box(new Rect(x, y, 440f, state.Phase == EditorPhase.Menu ? 170f : 150f), GUIContent.none);
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(x + 8f, y + 8f, 424f, 160f));

            if (!string.IsNullOrEmpty(_session.Banner))
                GUILayout.Label(_session.Banner);

            if (state.Phase == EditorPhase.Menu)
            {
                GUILayout.Label("Editor menu");
                GUILayout.Label("1 / Num1       Continue placing");
                GUILayout.Label("2 / Num2 / X   Clear all");
                GUILayout.Label("3 / Num3 / Y   Open game pause (Quit/Retry)");
                GUILayout.Label("Esc / B        Back");
            }
            else if (state.Phase == EditorPhase.Confirm)
            {
                if (state.MaxPlaceable < state.TargetCount)
                    GUILayout.Label(string.Format("Only {0} cells available — confirm {1}? Enter/A = yes, Esc/B = back",
                        state.MaxPlaceable, state.PlacedCount));
                else
                    GUILayout.Label(string.Format("Spawn these {0}? Enter/A = yes, Esc/B = back", state.PlacedCount));
            }
            else
            {
                GUILayout.Label(string.Format("Place obstacles {0}/{1}  (level {2})",
                    state.PlacedCount, state.MaxPlaceable, state.Level));
                GUILayout.Label(string.Format("Rows {0}..{1}  skin {2}/11 (appearance only — does not rotate the piece)",
                    state.RowMin, state.RowMax, state.Variant));
                GUILayout.Label("LMB/A place · RMB/wheel/Q/E/2/3/X/Y/bumpers cycle skin · Ctrl+Z/B undo · Esc menu · F1 · F2 scores");
                if (!string.IsNullOrEmpty(state.StatusMessage))
                    GUILayout.Label(state.StatusMessage);
            }
            GUILayout.EndArea();
        }

        private void DrawPendingBanner()
        {
            if (string.IsNullOrEmpty(RunState.PendingBanner)) return;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.Box(new Rect(12f, 12f, 480f, 40f), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(20f, 20f, 460f, 28f), RunState.PendingBanner);
        }

        private void DrawGameOverToast()
        {
            if (RunState.LastLocalRecord == null) return;
            if (Time.realtimeSinceStartup > _gameOverToastUntil && _gameOverToastUntil > 0f
                && !_localLbVisible)
                return;

            LocalScoreEntry e = RunState.LastLocalRecord;
            string line;
            if (RunState.LastLocalIsNewBest)
                line = string.Format("New mod record! {0:0}  (best: {1:0})", e.Score, RunState.LastLocalBest);
            else
                line = string.Format("Mod record: {0:0} (best: {1:0})", e.Score, RunState.LastLocalBest);

            float top = 56f;
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.Box(new Rect(12f, top, 420f, 36f), GUIContent.none);
            GUI.color = Color.white;
            GUI.Label(new Rect(20f, top + 8f, 400f, 24f), line);
        }

        private void DrawLocalLeaderboard()
        {
            LocalScoreboardDocument doc;
            try { doc = LocalScoreStore.Get(); }
            catch { return; }

            float w = 560f;
            float h = 360f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;
            _lbRect = new Rect(x, y, w, h);
            _lbRectValid = true;

            // Swallow mouse events over the panel so IMGUI clicks do not fall through (round-9 nit).
            Event ev = Event.current;
            if (ev != null && _lbRect.Contains(ev.mousePosition)
                && (ev.type == EventType.MouseDown || ev.type == EventType.MouseUp
                    || ev.type == EventType.MouseDrag || ev.type == EventType.ScrollWheel))
            {
                ev.Use();
            }

            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Box(_lbRect, GUIContent.none);
            GUI.color = Color.white;
            GUILayout.BeginArea(new Rect(x + 10f, y + 8f, w - 20f, h - 16f));
            GUILayout.Label("Local mod leaderboard (this PC only) — F2 to close");
            GUILayout.Label("Rank  Score   Lvl  When                 Settings");
            _lbScroll = GUILayout.BeginScrollView(_lbScroll, GUILayout.Height(h - 70f));
            IList<LocalScoreEntry> entries = doc.Entries;
            if (entries == null || entries.Count == 0)
            {
                GUILayout.Label("(no modded runs yet)");
            }
            else
            {
                LocalScoreEntry current = RunState.LastLocalRecord;
                for (int i = 0; i < entries.Count; i++)
                {
                    LocalScoreEntry e = entries[i];
                    bool mark = current != null
                        && Mathf.Abs(e.Score - current.Score) < 0.01f
                        && e.WhenLocal == current.WhenLocal;
                    string prefix = mark ? ">" : " ";
                    string when = e.WhenLocal ?? "";
                    if (when.Length > 19) when = when.Substring(0, 19);
                    GUILayout.Label(string.Format("{0}{1,3}  {2,7:0}  {3,3}  {4,-19}  {5}",
                        prefix, i + 1, e.Score, e.Level, when, e.SettingsSummary()));
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>GUI Y grows down; Input.mousePosition Y grows up.</summary>
        private static bool IsGuiMouseOver(Rect guiRect)
        {
            Vector2 guiMouse = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            return guiRect.Contains(guiMouse);
        }

        private void OnDestroy()
        {
            _ghost.DestroyAll();
            if (_instance == this) _instance = null;
        }
    }
}
