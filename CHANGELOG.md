# Changelog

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
