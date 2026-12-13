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
3. Runs that used the editor must **not** be submitted to Steam leaderboards or the local highscore (GAME_API §8).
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
- Cells = vanilla domain: x ∈ {±0.5, ±1.5, …, ±6.5}, y ∈ [ceil(TOWER_HEIGHT)+1, floor(TARGET_HEIGHT − CAMERA_OFFSET)] (whole rows).
  Snapping: x → nearest half-integer column, y → nearest row, clamped to the domain.
- Valid = inside the domain, not already chosen in this session, no overlap with existing colliders
  (`Physics2D.OverlapBox(cell, 0.9×0.9)` on the tower layer).
- Optional config `ExtendedArea` (default false): allow rows below rowMin down to the floor if the cell is free. Decide after testing.

## UX
- **Ghost preview:** semi-transparent obstacle sprite (prefab family `FLOOR_PUZZLE_PRO_PIECE_n`, colliders stripped) at the
  cursor cell, **green = valid, red = invalid**; faint outline of all valid cells; placed blocks shown solid with index 1–4.
- **Mouse:** the cursor moves the ghost (snapped); **LMB = place**; **RMB or wheel = rotate**; Ctrl+Z / MMB = undo.
- **Keyboard:** arrows/WASD move the cursor cell; Enter/Space = place; Backspace/Z = undo last; Q/E = rotate;
  Enter at N/4 = confirm; Esc = back / editor menu; F1 = toggle the hint panel.
- **Gamepad (`InControl.InputManager.ActiveDevice`):** D-pad/left stick move; A = place/confirm; B = undo/back; X/Y or bumpers = rotate;
  Start = editor menu.
- **Rotation note:** vanilla obstacles are 1×1 squares (half-integer x grid, 1-unit rows), so rotation has no gameplay effect.
  Implement "rotate" as cycling the visual variant 1–11 (real 90° rotation only if TEST_PLAN shows non-square variants). Spawning the
  chosen variant needs a custom effect replicating `SpawnPuzzleObstacleEffect` with a fixed resource name; v1 may use the vanilla
  effect (random cosmetic skin) and must say so.
- **Hint panel (IMGUI, top-left of the player viewport):** "Place obstacles 2/4", controls for the active device, validity message
  ("Cell occupied", "Outside allowed area"), level number, rows available.
- **Editor menu (Esc/Start):** Continue placing · Clear all · Open game pause menu (temporarily passes input through so Quit/Retry
  work; the session is cleaned up by the `Cleanup()` postfix).
- Mouse cursor visible during placement (`Cursor.visible = true`), restored afterwards.

## Saved layouts (secondary)
- Config `Mode`: `Live` (default: place every level), `LiveRecord` (place + save), `Replay` (per level the saved blocks are
  pre-filled; valid ones can be auto-confirmed if `ReplayAutoConfirm=true`, invalid ones must be fixed).
- File: `BepInEx/config/TrickyTowersPuzzleEditor/layouts/<name>.json` via `UnityEngine.JsonUtility` (present in Unity 5.5):
  `{ "version":1, "levels":[ { "level":1, "blocks":[ {"x":-6.5,"dy":0,"variant":3} ] } ] }`, `dy` = row − rowMin (tower-relative).
- Never crash on a bad file: log + on-screen message + continue in Live placement (still no randomness).

## Config (`BepInEx/config/sergaris.trickytowers.puzzleeditor.cfg`)
`General.Enabled` (true) · `General.Mode` (Live) · `General.LayoutName` (default) · `Editor.ExtendedArea` (false) ·
`Editor.ReplayAutoConfirm` (false) · `Debug.ProbeLogging` (true in dev builds).

## Out of scope
Multiplayer, other modes, changing the brick sequence or the laser, anything online, releases before in-game testing.
