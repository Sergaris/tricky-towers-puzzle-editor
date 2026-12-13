# In-game test plan (Cheese, only with the owner's permission; never online)

Setup: install BepInEx 5.4.23.6 **x86** into the game folder (owner's go needed), drop the plugin, launch once,
check `BepInEx/LogOutput.log` for "Tricky Towers Puzzle Editor … loaded".

## Skeleton (v0.0.x probes)
1. Endless Puzzle: finish batch 1 → log shows `[probe] _SpawnBlocks` then `[probe] GeneratePositions(...)` with 4 positions;
   compare with where the blocks appear (x half-integers, whole rows) → confirms coordinates = world space.
2. Race/Survival/local multiplayer Puzzle → no probe lines (hooks are Endless-Puzzle-only).
3. `Enabled=false` → log says no patches; game identical.

## Editor (when implemented)
4. The ghost follows the mouse, snaps to columns ±0.5…±6.5 and rows; green/red is correct (occupied, outside the area, duplicate).
5. LMB place ×4, counter 1/4…4/4; undo (Ctrl+Z, Backspace, B) removes the last; confirm spawns exactly at the chosen cells.
6. A full level with keyboard only, and with gamepad only.
7. Esc during placement never spawns random blocks; editor menu → game pause menu → Quit and Retry work, no stuck state, no errors.
8. Tower close to the laser (few or no free rows) → the editor offers confirming fewer blocks; the vanilla NRE case is not hit.
9. Steam overlay (Shift+Tab) during placement → the editor is still responsive after closing it.
10. Pressing J (Undo spell) during placement does nothing; after confirm the Undo spell works as before.
11. Game over after an edited run → no leaderboard upload (log + leaderboard), highscore unchanged.
12. Check that every `FLOOR_PUZZLE_PRO_PIECE_1..11` is 1×1 (decides whether rotation is cosmetic).
13. Can falling bricks reach columns ±6.5 in Endless Puzzle? (GAME_API §3 note.)
14. Replay mode: record a 3-level layout, replay it, corrupt the JSON → message, no crash, no randomness.
15. Retry twice and quit to the menu → start another mode: no leftover ghosts, no input blocking.
