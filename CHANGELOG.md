# Changelog

## 0.1.6 — 2026-12-14
What's new for players:
- **Wider placement zone:** obstacles can be placed up to ±18.5 columns from the centre (38 columns; was 14). `Editor.MaxAbsX`, range 6.5–20.5.
- **Placing below the last piece's height:** the lowest allowed row is no longer "above the whole tower"; rows down to the visible bottom of the screen are allowed. Overlap with tower bricks is still blocked. `Editor.LowerPlacement`.
- **Fall speed grows ~30% slower** with tower height (the extra speed per unit of height is multiplied by 0.7; the starting speed and fast drop are unchanged). `Gameplay.FallSpeedAccelerationFactor`, range 0.1–1.0.
- **+1 concrete block every 3 levels:** 4 blocks at levels 1–3, 5 at levels 4–6, and so on, up to 12. `Editor.ExtraObstacleEveryNLevels`, `Editor.MaxObstaclesPerLevelUp`.
- **Separate local leaderboard (F2)** for modded runs, saved on this PC in `BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json`; works in menus too. Setup keeps the file on update and uninstall.
- **Modded runs do not go to Steam:** any run that used the editor or the slower fall speed is skipped by the Steam leaderboard; ordinary runs and other modes are unaffected.
- Editor menu: keys `1` / NumPad `1`, `2` / NumPad `2`, `3` / NumPad `3`; the misleading "A = continue" hint was removed.
- Fixes: the red/green ghost is drawn above tower bricks; Setup refuses a second running instance and writes one log per start (millisecond names); finalizer clears the "modded run" flag even if the game's cleanup throws; multiplayer controllers clear it too; F2 panel clicks do not reach the game; the editor installs all-or-nothing.
- In-game test results are in the README (Status / Known limits).

Developer notes (rounds of review):
- **Round-10 (in-game findings on 5e411d2):** ghost/markers `sortingOrder=32000` + z toward camera so red/green ghosts are not hidden behind tower sprites; always Info-log allowed row range (min..max, H, camera bottom) on editor open and each placed cell; speed Info log when modded drop speed changes by ≥0.5 (H, vanilla, modded, factor); editor menu digits accept Alpha1–3 and Keypad1–3 (HandleAction no longer early-returns before menu); installer single-instance named mutex + log filenames with milliseconds; README EN+RU document menu keys.
- **Editor.MaxAbsX** (default 18.5, range 6.5–20.5): dynamic half-integer columns (`Floor(clamp)+0.5`). Invalid layout cells outside the domain stay red — never silently clamped.
- **Editor.LowerPlacement** (default true, replaces ExtendedArea): lower rows use camera `bottomEdge`; overlap test centre fixed to `(x, y−0.5)`; layout `dy` stored vs vanilla rowMin (`ceil(H)+1`).
- **Gameplay.FallSpeedAccelerationFactor** (default 0.7): scales only the tower-height term of fall speed; separate Harmony ID so a speed-patch failure cannot unpatch the editor; factor ≠ 1 marks the run edited.
- **Editor.ExtraObstacleEveryNLevels** / **MaxObstaclesPerLevelUp** (defaults 3 / 12): placeable count `4 + floor((level−1)/N)` capped; session `MaxPlaceable = min(N, freeCells)`.
- **Local mod leaderboard**: modded runs (editor used and/or fall factor ≠ 1) recorded once at RegisterScore-skip into `BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json` (atomic write, corrupt-tolerant). Top 50 + last 20. F2 IMGUI panel (host created at plugin load so F2 works in menus); game-over toast. Vanilla runs still go to Steam and are not added locally. Installer keeps the scores file on update/uninstall.
- HUD: skin wording clarifies appearance ≠ rotate. Config aliases: legacy `ExtendedArea` still binds.
- **Round-7:** remake EditedRun after `LeaderboardGameTypeCtor` ClearEdited for Endless Puzzle + speed; Update remakes from gate state (not a sticky bool); Cleanup nulls captured DropSpeedController before ClearEdited; safety-core Harmony (LeaderboardGuard/Cleanup/ctors) all-or-nothing before editor/speed; public-overlay README EN+RU 1:1.
- **Round-9:** Cleanup Harmony Finalizer clears gate even if vanilla Cleanup throws; Online/Local multiplayer GTC ctors clear gate; editor SpawnBlocks+InputBlock all-or-nothing; F2 panel swallows mouse clicks over its rect.

## 0.1.5 — 2026-12-13 (unreleased, untested in game)
- **B1 (blocking):** Reinstall/update over Setup's own install no longer drops winhttp/core. `keepBep = probe.KeepExisting && (previous == null || previous.KeptExistingBepInEx)` so Setup-owned BepInEx is refreshed in place.
- Warn / treat as broken when `BepInEx/core` exists without `winhttp.dll` (full pack install).
- E2E tests via real `Installer.Install`/`Uninstall`: install twice, install→update→uninstall identity, pre-existing Bep kept, user files survive, partial-failure rollback.

## 0.1.4 — 2026-12-13 (unreleased, untested in game)
- **B1 (blocking):** Uninstall no longer `Directory.Delete(BepInEx, true)`. Only manifest `Created`/`Replaced` files are removed/restored; empty dirs pruned bottom-up. Update/Reinstall overwrites in place (no full uninstall). User layouts, configs, logs, other plugins survive. Legacy `OwnedDirs` ignored.
- Install state saved after each copied file (partial installs tracked before elevate/retry).
- BepInEx detection: require `BepInEx/core/BepInEx.dll` (lone `winhttp.dll` ≠ installed); PE arch check; warn on x64.
- `THIRD-PARTY-NOTICES.md` (+ BepInEx LGPL notice, `LICENSES/`) in zips and Setup embed; zip entries use fixed timestamps for reproducible hashes.
- Installer unit tests: user files survive uninstall/update; ProbeBepInEx cases.

## 0.1.3 — 2026-12-13 (unreleased, untested in game)
- Windows Setup.exe (`TrickyTowersPuzzleEditor-Setup-<ver>.exe`): Steam auto-detect (registry + libraryfolders.vdf), manual folder pick, verifies `TrickyTowers.exe`, embeds sha256-verified BepInEx 5.4.23.6 x86 + plugin; keeps existing BepInEx and updates plugin only; backups; uninstall of owned files; refuse if game running; RU/EN UI; elevate only when the game folder is not writable.
- `build.sh` also packs manual zips, prints sha256, runs `tools/VerifyInstallerPayloads` (embedded bepinex.zip size/hash vs source zip).
- README: Setup / manual install / uninstall / controls / known limits / early-test + bug-report note.

## 0.1.2 — 2026-12-13 (unreleased, untested in game)
- Polish (review round 2): restore cursor after pause; refuse `_PauseGame` if `_pauseMenu` is null and restore `timeScale` on exit; ProbeOnly bounds without live physics at origin; `ClearEdited` also on leaderboard GTC ctor; layer set only on create/change; document 2/3 and X/Y skin cycling; chosen-skin spawn omits random decorative grass.

## 0.1.1 — 2026-12-13 (unreleased, untested in game)
- **B1:** Clear `EditedRun` in Puzzle `Cleanup` (after RegisterScore) so Race/Survival/online scores are never skipped; unit-tested `EditedRunGate` lifecycle.
- **B2:** Menu 3 / gamepad Y opens game pause via `_PauseGame`; Resume (or Esc if pause never up) returns to placement — no soft-lock.
- **B3:** Ghost/markers use `WBTools.SetLayerRecursively(worldContainer.layer)`; colliders disabled immediately before Destroy.
- **M1:** Menu labels match gamepad (X clear, Y pause, B back).
- **M2:** Esc/B on confirm leaves Confirm → Placing.
- **M3:** Confirm spawns the chosen skin via `SpawnFixedPuzzleObstacleEffect` (fixed `FLOOR_PUZZLE_PRO_PIECE_n`; no random decorative grass).
- **M4:** `Debug.ProbeOnly` keeps vanilla placement and logs GeneratePositions + prefab BoxCollider2D bounds.
- **M5:** Removed dead OverlapBox try/catch.
- **M6:** Failed editor open marks edited + on-screen banner.
- **M7:** LiveRecord missing file = empty layout, no warning.
- Logic unit tests: 26.

## 0.1.0 — 2026-12-13 (unreleased, untested in game)
- Endless Puzzle placement editor: intercepts `_SpawnBlocks`, ghost preview, grid snap, mouse/keyboard/gamepad, undo, confirm, hint panel, editor menu.
- Spawns confirmed blocks through vanilla delay/audio + `_endFlowEffect`.
- Blocks game input while editing; leaderboard skip for edited runs; Live/LiveRecord/Replay layouts.
- Pure logic library + unit tests; config toggles.

## 0.0.1 — 2026-12-13 (unreleased, untested in game)
- Project scaffold: BepInEx 5.4.23.6 (x86) + HarmonyX plugin targeting net35 / Unity 5.5.1p3 Mono.
- Read-only probes; build.sh; docs SPEC/TEST_PLAN.
