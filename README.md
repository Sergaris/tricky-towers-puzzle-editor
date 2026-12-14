# Tricky Towers Puzzle Editor

A BepInEx 5 mod for **Tricky Towers** (Steam, Windows). In **Endless Puzzle** ("Puzzle Challenge") you place the obstacle blocks of every level-up yourself: an in-game editor with a ghost preview, grid snapping, mouse, keyboard and gamepad, undo and confirm. No randomness in obstacle positions while the mode is on.

Status: **v0.1.6 — tried in the real game on one Windows PC (Steam build 4284942, 14 December 2026).** Confirmed there: Setup install / update / uninstall (command line), the editor at level-up, placing in the wider area and below the last piece's height, editor menu keys, the F2 local leaderboard (clicks over the panel do not reach the game), modded runs skipped by Steam, Survival not affected. **Not confirmed yet:** the slower fall-speed growth on tall towers (only the starting value was logged), the extra block every 3 levels (level 4+ was not reached), whether the red ghost is always drawn above tower bricks, the Setup single-instance guard, gamepad, other PCs and Windows versions. Prefer the Setup.exe for friends; report bugs with `BepInEx/LogOutput.log`.

## Features
- Opt-in editor for Endless Puzzle only (`Enabled=false` → no Harmony patches).
- At each level-up obstacle spawn the game pauses in placement mode (no random fallback).
- Ghost preview snapped to the obstacle grid; green/red validity; undo; N/target counter; confirm → vanilla spawn effects.
- Wider grid via `Editor.MaxAbsX` (default 18.5 → 38 columns; range 6.5–20.5; 6.5 restores v0.1.5's 14). Invalid layout cells stay red (never clamped).
- `Editor.LowerPlacement` (default true): place below the vanilla tower-top row when free and on-camera; overlap centre `(x, y−0.5)`.
- `Gameplay.FallSpeedAccelerationFactor` (default 0.7, range 0.1–1.0): scales only the height-based fall-speed ramp; fast-drop unchanged; ≠1 marks the run edited (Steam skipped).
- More obstacles over time: `Editor.ExtraObstacleEveryNLevels` (default 3; 0 = always 4) / `Editor.MaxObstaclesPerLevelUp` (default 12, range 4–40).
- Mouse / keyboard / gamepad (InControl). Hint panel + Esc editor menu (pause/Quit/Retry).
- Edited / slowed runs are not submitted to Steam; they go to a **local mod leaderboard** JSON on this PC (`LocalLeaderboard.Enabled`, toggle `LocalLeaderboard.ToggleKey` default F2 — works in menus too). Vanilla runs (editor never opened and factor == 1) still use Steam and are not added locally.
- Optional `LiveRecord` / `Replay` layouts in `BepInEx/config/TrickyTowersPuzzleEditor/layouts/`.
- Chosen skin 1–11 is spawned (appearance only — does not rotate the piece). Keys 2/3 and gamepad X/Y also cycle skin while placing. `Debug.ProbeOnly=true` keeps vanilla placement and logs grid + prefab collider bounds (no live physics samples).

## Requirements
- Tricky Towers on Steam for Windows (tested target: Steam build 4284942, Unity 5.5.1p3, 32-bit).
- BepInEx 5.4.23.6 **x86** (the game is 32-bit; the x64 build will not load). The Setup embeds this build.

## Install via Setup (recommended)
1. Close Tricky Towers.
2. Download the release zip, unpack it, run `TrickyTowersPuzzleEditor-Setup-<ver>.exe`.
3. Press **Install**. The Setup finds the game through Steam (all libraries) or lets you pick the folder with `TrickyTowers.exe`. It installs BepInEx x86 + the plugin (keeps an existing BepInEx and only updates the plugin). User layouts, configs, and the local scores file are kept on update/uninstall. No admin rights unless the game folder is not writable.
4. Start the game through Steam. Check `BepInEx/LogOutput.log`.
5. Language follows Windows (Russian / English); override with `--lang ru` or `--lang en`.

This is a **test build** — see Known limits for what is not verified yet. If something breaks, send `BepInEx/LogOutput.log`.

## Manual install
1. Unzip `TrickyTowersPuzzleEditor-<ver>-with-BepInEx-5.4.23.6-x86.zip` into the game folder (next to `TrickyTowers.exe`), **or** install BepInEx x86 yourself and unzip the plugin-only zip under `BepInEx/plugins/`.
2. Start the game once and check `BepInEx/LogOutput.log`.
3. Config: `BepInEx/config/sergaris.trickytowers.puzzleeditor.cfg`.
   Local scores: `BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json`.
Do not play online with the mod.

## Uninstall
- Setup: run Setup.exe → **Uninstall** (removes only what that install added; layouts, configs, and the local scores file are kept).
- Manual: delete `BepInEx/plugins/TrickyTowersPuzzleEditor`. To remove BepInEx fully: also delete `BepInEx/`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` (that also removes scores/layouts unless you copy them out first).

## Controls
- Mouse: aim, LMB place, wheel / RMB cycle skin (appearance only). Keyboard and gamepad (InControl) also work.
- Undo; N/target counter; confirm. Esc: editor menu (continue / clear / game pause).
- Editor menu keys: `1` / NumPad `1` = continue; `2` / NumPad `2` / X = clear all; `3` / NumPad `3` / Y = game pause; Esc / B = back.
- Keys 2/3 and gamepad X/Y cycle skin 1–11 while placing.
- F2 (configurable): toggle the local mod leaderboard panel (works in menus and during Puzzle).

## Known limits
- Endless Puzzle singleplayer only; online must stay vanilla.
- Not verified in the real game yet: fall-speed growth on tall towers, the extra block every 3 levels, red ghost over tower bricks, Setup single-instance guard, gamepad.
- Target Steam build 4284942 / Unity 5.5.1p3 Mono x86.
- `ProbeOnly=true` keeps vanilla random placement (probe logs only).

## Building from source
You need the .NET SDK 8 or newer and python3. The game's assemblies are not included in this repository; point the build at your own copy of the game:

```bash
TT_GAME_MANAGED="/path/to/Tricky Towers/TrickyTowers_Data/Managed" ./build.sh
./tests/run_static_checks.sh
```

The script downloads BepInEx (sha256-checked), compiles the plugin, builds the Windows Setup.exe (works on Linux CI via Windows targeting), packs the manual zips, verifies the embedded BepInEx payload, and prints sha256.

## License
MIT, see LICENSE. Third-party components are listed in THIRD-PARTY-NOTICES.md. Tricky Towers is a trademark of WeirdBeard; this project is not affiliated with or endorsed by WeirdBeard.

---

# Tricky Towers Puzzle Editor

Мод на BepInEx 5 для **Tricky Towers** (Steam, Windows). В режиме **«Бесконечная головоломка»** (Puzzle Challenge) блоки-препятствия на каждом level-up ставишь сам: редактор прямо в игре с прозрачным предпросмотром, привязкой к сетке, мышью, клавиатурой и геймпадом, отменой и подтверждением. Пока режим включён, случайных позиций препятствий нет.

Статус: **v0.1.6 — проверена в реальной игре на одном Windows-ПК (Steam build 4284942, 14 декабря 2026).** Там подтверждено: установка / обновление / удаление через Setup (командная строка), редактор на новом уровне, расстановка в более широкой области и ниже высоты последнего куска, клавиши меню редактора, локальная таблица F2 (клики над панелью не доходят до игры), забеги с модом не уходят в Steam, Survival не затронут. **Пока не подтверждено:** замедленный рост скорости падения на высоких башнях (в логе только стартовое значение), лишний блок каждые 3 уровня (до 4-го уровня не дошли), всегда ли красный призрак рисуется поверх кирпичей башни, защита Setup от двойного запуска, геймпад, другие ПК и версии Windows. Для друзей удобнее Setup.exe; баги — с `BepInEx/LogOutput.log`.

## Возможности
- Редактор только для Endless Puzzle (`Enabled=false` → никаких патчей Harmony).
- На каждом спавне препятствий при level-up игра встаёт в режим расстановки (без случайного fallback).
- Призрак на сетке; зелёный/красный валидность; отмена; счётчик N/цель; подтверждение → ванильные эффекты спавна.
- Шире сетка через `Editor.MaxAbsX` (по умолчанию 18.5 → 38 колонок; диапазон 6.5–20.5; 6.5 возвращает 14 как в v0.1.5). Невалидные ячейки раскладки остаются красными (без тихого clamp).
- `Editor.LowerPlacement` (по умолчанию true): можно ставить ниже ванильного ряда над башней, если свободно и в кадре; центр overlap `(x, y−0.5)`.
- `Gameplay.FallSpeedAccelerationFactor` (по умолчанию 0.7, диапазон 0.1–1.0): масштабирует только прирост скорости падения от высоты; быстрый сброс не трогается; ≠1 помечает забег как edited (Steam пропускается).
- Больше препятствий со временем: `Editor.ExtraObstacleEveryNLevels` (по умолчанию 3; 0 = всегда 4) / `Editor.MaxObstaclesPerLevelUp` (по умолчанию 12, диапазон 4–40).
- Мышь / клавиатура / геймпад (InControl). Панель подсказок + меню Esc (пауза/Выход/Retry).
- Edited / замедленные забеги не уходят в Steam; пишутся в **локальную таблицу мода** на этом ПК (`LocalLeaderboard.Enabled`, хоткей `LocalLeaderboard.ToggleKey` по умолчанию F2 — работает и в меню). Ванильные забеги (редактор не открывался и factor == 1) по-прежнему идут в Steam и в локальную таблицу не добавляются.
- Опционально `LiveRecord` / `Replay` раскладки в `BepInEx/config/TrickyTowersPuzzleEditor/layouts/`.
- Выбранный скин 1–11 реально спавнится (только внешний вид — кусок не поворачивается). Клавиши 2/3 и X/Y на геймпаде тоже листают скин. `Debug.ProbeOnly=true` оставляет ванильную расстановку и пишет в лог сетку + bounds префаба (без живой физики в мире).

## Требования
- Tricky Towers в Steam для Windows (целевая сборка: Steam 4284942, Unity 5.5.1p3, 32 бита).
- BepInEx 5.4.23.6 **x86** (игра 32-битная; x64 не загрузится). Setup вшивает эту сборку.

## Установка через Setup (рекомендуется)
1. Закройте Tricky Towers.
2. Скачайте релизный zip, распакуйте, запустите `TrickyTowersPuzzleEditor-Setup-<ver>.exe`.
3. Нажмите **«Установить»**. Setup находит игру через Steam (все библиотеки) или даёт выбрать папку с `TrickyTowers.exe`. Ставится BepInEx x86 + плагин (существующий BepInEx сохраняется, обновляется только плагин). Раскладки, конфиги и файл локальных очков сохраняются при обновлении/удалении. Права администратора нужны только если в папку игры нельзя писать.
4. Запустите игру через Steam. Проверьте `BepInEx/LogOutput.log`.
5. Язык — как у Windows (русский / английский); принудительно: `--lang ru` или `--lang en`.

Это **тестовая сборка** — что ещё не проверено, смотрите в «Известных ограничениях». При проблемах пришлите `BepInEx/LogOutput.log`.

## Ручная установка
1. Распакуйте `TrickyTowersPuzzleEditor-<ver>-with-BepInEx-5.4.23.6-x86.zip` в папку игры (рядом с `TrickyTowers.exe`), **или** поставьте BepInEx x86 сами и распакуйте plugin-only zip в `BepInEx/plugins/`.
2. Запустите игру один раз и проверьте `BepInEx/LogOutput.log`.
3. Конфиг: `BepInEx/config/sergaris.trickytowers.puzzleeditor.cfg`.
   Локальные очки: `BepInEx/config/sergaris.trickytowers.puzzleeditor.scores.json`.
Не играйте по сети с установленным модом.

## Удаление
- Setup: Setup.exe → **«Удалить»** (снимается только то, что поставила эта установка; раскладки, конфиги и файл локальных очков остаются).
- Вручную: удалите `BepInEx/plugins/TrickyTowersPuzzleEditor`. Чтобы убрать BepInEx полностью: также `BepInEx/`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` (тогда пропадут и scores/layouts, если заранее не скопировать).

## Управление
- Мышь: прицел, ЛКМ — поставить, колесо / ПКМ — сменить скин (только внешний вид). Клавиатура и геймпад (InControl) тоже.
- Отмена; счётчик N/цель; подтверждение. Esc: меню редактора (продолжить / очистить / пауза игры).
- Клавиши меню редактора: `1` / NumPad `1` = продолжить; `2` / NumPad `2` / X = очистить всё; `3` / NumPad `3` / Y = пауза игры; Esc / B = назад.
- Клавиши 2/3 и X/Y на геймпаде листают скин 1–11.
- F2 (настраивается): панель локальной таблицы мода (работает в меню и во время Puzzle).

## Известные ограничения
- Только одиночный Endless Puzzle; онлайн должен оставаться ванильным.
- В реальной игре ещё не проверено: рост скорости падения на высоких башнях, лишний блок каждые 3 уровня, красный призрак поверх кирпичей башни, защита Setup от двойного запуска, геймпад.
- Целевая сборка Steam 4284942 / Unity 5.5.1p3 Mono x86.
- `ProbeOnly=true` оставляет ванильную случайную расстановку (только логи зондов).

## Сборка из исходников
Нужны .NET SDK 8+ и python3. Сборок игры в репозитории нет; укажите путь к своей копии:

```bash
TT_GAME_MANAGED="/path/to/Tricky Towers/TrickyTowers_Data/Managed" ./build.sh
./tests/run_static_checks.sh
```

Скрипт скачивает BepInEx (с проверкой sha256), собирает плагин, Windows Setup.exe (на Linux CI через Windows targeting), пакует zip’ы, проверяет вшитый BepInEx и печатает sha256.

## Лицензия
MIT, см. LICENSE. Сторонние компоненты — в THIRD-PARTY-NOTICES.md. Tricky Towers — торговая марка WeirdBeard; проект не связан с WeirdBeard и не одобрен ими.
