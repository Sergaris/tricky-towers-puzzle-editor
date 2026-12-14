# SPEC — Endless Puzzle obstacle placement editor

Goal (from the user): in Endless Puzzle ("Puzzle Challenge") the 4 obstacle blocks that appear on every level-up are
placed **by the player**, through a **convenient in-game interface**. In this mode there is **no randomness in
obstacle positions at all**. Saved layouts are a secondary feature.

## Hard rules
1. **Never** fall back to random positions inside the mode. Cancel/Esc during placement returns to placement (or opens the
   editor menu); it never randomises. If a saved layout entry is invalid at runtime it is shown pre-filled in red and the
   player must fix it.
2. Singleplayer only: the only gameplay hook is `EndlessPuzzleGameModePlayController._SpawnBlocks` (class used only by Endless
   Puzzle). Online/local multiplayer and other modes must behave exactly as vanilla. `Enabled=false` in config → zero patches.
3. Runs that used the editor must **not** be submitted to Steam leaderboards or the local highscore.
4. Never leave the run stuck: every editor session ends by enqueueing the spawn effects + `_endFlowEffect`, or the run is quit.

## Flow
1. Level-up → vanilla raises the laser → `_SpawnBlocks` prefix (mod active, `BRICKS_ZAPPED == 0`) returns false and opens
   the editor session for player 0.
2. Placement mode: brick spawning is already disabled by vanilla; game input is swallowed (`InputManager._HandleInput` prefix);
   the editor runs on unscaled time.
3. The player places blocks one by one (counter **N/4**), with undo.
4. At 4/4 → confirm step ("Spawn these 4? Enter/A = yes, Esc/B = back"). If fewer than 4 valid cells exist (tower close to the
   laser) the player may confirm fewer, explicitly ("Only K cells available — confirm K").
5. Confirm → per block enqueue the vanilla sequence (`DelayEffect(0.1f)`, spawn sound, `SpawnPuzzleObstacleEffect`), then
   `DelayEffect(0.3f)` and `_endFlowEffect`. Close the session, restore input, record the layout if recording.

## Grid and validity
- Columns from `Editor.MaxAbsX` (default 18.5 → ±18.5, 38 columns; 6.5 → v0.1.5's 14). M = Floor(clamp)+0.5.
  Rows: vanilla V = ceil(TOWER_HEIGHT)+1 … floor(TARGET_HEIGHT − CAMERA_OFFSET). With `LowerPlacement`
  the lower bound is L = min(V, max(1, ceil(camera.bottomEdge)+1)). Snapping uses the session grid.
- Valid = inside the domain, not already chosen, no overlap (`OverlapBox` centre **(x, y−0.5)**, size ~0.9).
- Layout cells outside MaxAbsX stay red — never silently clamped. Layout `dy` is relative to **vanilla** V, not L.

## UX
- **Ghost preview:** semi-transparent obstacle sprite (prefab family `FLOOR_PUZZLE_PRO_PIECE_n`, colliders stripped) at the
  cursor cell, **green = valid, red = invalid**; faint outline of all valid cells; placed blocks shown solid with index 1–4.
- **Mouse:** the cursor moves the ghost (snapped); **LMB = place**; **RMB or wheel = cycle skin**; Ctrl+Z / MMB = undo.
- **Keyboard:** arrows/WASD move the cursor cell; Enter/Space = place; Backspace/Z = undo last; Q/E = cycle skin;
  Enter at N/target = confirm; Esc = back / editor menu; F1 = hint panel; F2 = local mod leaderboard.
- **Gamepad (`InControl.InputManager.ActiveDevice`):** D-pad/left stick move; A = place/confirm; B = undo/back; X/Y or bumpers = cycle skin;
  Start = editor menu.
- **Skin ≠ rotate:** obstacles are 1×1; cycling variant 1–11 only changes appearance (HUD must not say "rotate").
- **Hint panel (IMGUI):** "Place obstacles k/N", skin index, validity message, level, rows.
- **Editor menu (Esc/Start):** Continue placing · Clear all · Open game pause menu (temporarily passes input through so Quit/Retry
  work; the session is cleaned up by the `Cleanup()` postfix).
- Mouse cursor visible during placement (`Cursor.visible = true`), restored afterwards.

## Saved layouts (secondary)
- Config `Mode`: `Live` (default: place every level), `LiveRecord` (place + save), `Replay` (per level the saved blocks are
  pre-filled; valid ones can be auto-confirmed if `ReplayAutoConfirm=true`, invalid ones must be fixed).
- File: `BepInEx/config/TrickyTowersPuzzleEditor/layouts/<name>.json` via `UnityEngine.JsonUtility` (present in Unity 5.5):
  `{ "version":1, "levels":[ { "level":1, "blocks":[ {"x":-6.5,"dy":0,"variant":3} ] } ] }`, `dy` = row − **vanilla** rowMin.
- Never crash on a bad file: log + on-screen message + continue in Live placement (still no randomness).

## Fall speed / obstacle count
- `Gameplay.FallSpeedAccelerationFactor` (default 0.7): `v' = start + (v − start)·f`. Fast-drop untouched. ≠1 → edited run.
- Obstacles per level-up: `N = 4 + floor((level−1)/ExtraObstacleEveryNLevels)`, capped by `MaxObstaclesPerLevelUp` (everyN=0 → always 4).

## Local mod leaderboard
- Runs that skip Steam (`EditedRunGate`) are recorded once to `BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json`
  (score, local time, level, obstacles placed, key settings, mod version). Top 50 + last 20. Corrupt → backup + empty.
- Vanilla runs (editor never opened and factor == 1) go to Steam as before and are **not** added locally.
- F2 toggles an IMGUI table; brief game-over toast. Installer keeps the file on update/uninstall.

## Config (`BepInEx/config/sergaris.trickytowers.puzzleeditor.cfg`)
`General.Enabled` (true) · `General.Mode` (Live) · `General.LayoutName` (default) ·
`Editor.MaxAbsX` (18.5) · `Editor.LowerPlacement` (true) · `Editor.ExtraObstacleEveryNLevels` (3) ·
`Editor.MaxObstaclesPerLevelUp` (12) · `Editor.ReplayAutoConfirm` (false) ·
`Gameplay.FallSpeedAccelerationFactor` (0.7) ·
`LocalLeaderboard.Enabled` (true) · `LocalLeaderboard.ToggleKey` (F2) ·
`Debug.ProbeLogging` (true in dev builds) · `Debug.ProbeOnly` (false).
Legacy `Editor.ExtendedArea` still binds but `LowerPlacement` is preferred.

## Out of scope
Multiplayer, other modes, changing the brick sequence or the laser, anything online, releases before in-game testing.
