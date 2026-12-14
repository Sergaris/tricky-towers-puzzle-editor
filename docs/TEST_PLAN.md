# In-game test plan (Cheese, only with the owner's permission; never online)

Setup: install BepInEx 5.4.23.6 **x86** into the game folder (owner's go needed), drop the plugin, launch once,
check `BepInEx/LogOutput.log` for "Tricky Towers Puzzle Editor 0.1.2 loaded".

Config file (created on first launch): `BepInEx/config/sergaris.trickytowers.puzzleeditor.cfg`.

## A. Master switch / isolation
1. `General.Enabled = false` → log: "Disabled in config; no patches"; Endless Puzzle level-up places **vanilla random** obstacles; no editor UI.
2. Re-enable `Enabled = true`, restart game. Race / Survival / local multiplayer Puzzle → **no** editor UI, no input block, vanilla behaviour.
3. Endless Puzzle only: after batch 1 (first 6 bricks), laser rises → editor opens (log `[patch] …_SpawnBlocks() prefix` and `[editor] open …`). **No** random blocks appear until confirm.

## B. Placement UX (untested in game until run)
4. **(B3)** Ghost is **visible** on the tower camera (same layer as obstacles); green/red tint works; placed markers visible; no one-frame brick shove from ghost colliders.
5. Ghost follows the mouse; snaps to columns ±0.5…±6.5 and whole rows between TOWER_HEIGHT+1 and TARGET_HEIGHT−CAMERA_OFFSET.
6. Green = free cell; red = occupied / outside / duplicate. Validity message in the hint panel.
7. LMB (or Enter/Space / gamepad A) places; counter shows 1/4…4/4; at 4/4 confirm prompt appears.
8. Undo: Ctrl+Z, Backspace, Z, MMB, or gamepad B removes the last block.
9. **(M2)** On confirm prompt, Esc/B returns to placing (does **not** open the editor menu / bounce straight back to confirm). Enter/A from a full set re-opens confirm.
10. **(M3)** RMB / wheel / Q/E / bumpers cycle skin 1–11; after confirm the **spawned** obstacle uses that skin (not a random other one). Log: `fixed-variant effects enqueued`.
11. Confirm → blocks on chosen cells with spawn sound; brick spawning resumes; Undo spell (J) works again after confirm.
12. During placement, J (Undo spell) and brick moves do nothing. F1 toggles the hint panel.
13. Confirm-frame leak: after confirm, Space/Enter on that same frame must not move/rotate a new brick.

## C. Keyboard-only and gamepad-only
14. One full level using only keyboard (WASD/arrows, Enter, Backspace, Q/E, Esc).
15. **(M1)** Gamepad-only: D-pad/stick aim; A place/confirm; B undo/back; bumpers cycle skin; Start → menu; in menu **X = Clear all**, **Y = Open game pause**, B/Esc = back. Gamepad-only player can Quit/Retry via Y → pause menu.

## D. Cancel / menu / lifecycle (no randomness)
16. Esc during placing → editor menu. Esc/B again → continue placing. **Never** spawns random blocks.
17. **(B2)** Editor menu → key `3` or gamepad Y → game pause opens **immediately** (or banner asks for Esc). Resume returns to the editor (ghost back, input blocked again, still no obstacles until confirm). Esc while pause never appeared also returns to editor. Quit/Retry still clean.
18. Editor menu → pause → Retry twice, then quit to menu → start Race: no ghost, no input block.
19. **(B1)** After an edited Puzzle run (even quit mid-level), play Endless Race / Endless Survival (and if owner allows: a local/online match) → scores **do** register. Puzzle game-over after edit → log `[leaderboard] skipped RegisterScore`; Puzzle highscore unchanged.
20. Steam overlay (Shift+Tab) during placement → after close, editor still responds (unscaled time).

## E. Edge cases
21. Tower close to the laser (few/no free rows) → confirm K&lt;N (or 0); vanilla NRE must **not** occur.
22. `Editor.LowerPlacement = true` → rows below vanilla rowMin aimable when free and on-camera; `false` → vanilla lower bound.
23. **(M6)** If editor open fails (force via broken state if reproducible) → banner on screen, 0 obstacles, no random, `EditedRun` set so score still skipped.

## H. v0.1.6 (untested in game until owner runs them)
33. `MaxAbsX=18.5` → 38 columns aimable; `MaxAbsX=6.5` → 14 (v0.1.5). Layout cell with |x|>M stays red.
34. Lower placement: overlap under a brick rejects; dy in saved JSON matches vanilla rowMin.
35. `FallSpeedAccelerationFactor=0.7` → slower height ramp; fast-drop unchanged; factor≠1 → Steam skip + local record.
36. Level 4 with EveryN=3 → place 5 obstacles; cap respected.
37. F2 opens local leaderboard; game-over toast "Mod record" / "New mod record!"; scores.json survives Setup uninstall/update.
38. Vanilla run (editor never opened, factor=1) → Steam submit, **no** local entry. Edited finish logs skipped RegisterScore **once**.

## F. Layouts (secondary)
24. **(M7)** `Mode = LiveRecord`, `LayoutName = test` with **no** prior file → no "Layout load failed" banner; first confirm creates the JSON.
25. Play 3 level-ups placing deliberately → `BepInEx/config/TrickyTowersPuzzleEditor/layouts/test.json` has `version`, `levels[].level`, `blocks[].x/dy/variant`.
26. `Mode = Replay`, `ReplayAutoConfirm = false` → pre-fill; invalid cells red; fix then confirm; no randomness.
27. `ReplayAutoConfirm = true` with valid layout → auto-spawns when all cells valid.
28. Corrupt JSON → message, Live placement, **no crash**, **no random**.

## G. Coordinate / asset probes
29. **(M4)** Set `Debug.ProbeOnly = true`, restart. Endless Puzzle level-up stays **vanilla** (random obstacles). Log shows `[probe] GeneratePositions(...)` with 4 points **and** `[probe] FLOOR_PUZZLE_PRO_PIECE_n BoxCollider2D size=… offset=…`. Compare probe positions to where blocks appear (pivot vs centre). Then set ProbeOnly=false for normal editor use.
30. With ProbeOnly=false: confirm a cell; spawned obstacle world position matches the ghost cell (half-integer x, whole y).
31. Visually check skins 1–11 are 1×1.
32. Can falling bricks reach columns ±6.5 in Endless Puzzle?
