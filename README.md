# Tricky Towers Puzzle Editor

A BepInEx 5 mod for **Tricky Towers** (Steam, Windows). In **Endless Puzzle** ("Puzzle Challenge") the game drops 4 obstacle blocks at random spots on every level-up. With this mod **you decide where they go**: an in-game placement editor with a ghost preview, grid snapping, mouse, keyboard and gamepad controls, undo and a confirm step. No randomness in obstacle positions while the mode is on.

> **Status: v0.1.5 early test build — not yet verified in the real game.** Prefer the Setup.exe for friends; report bugs with `BepInEx/LogOutput.log`.

## Features
- Placement mode on every level-up: the game waits until you have placed the blocks.
- Ghost preview that shows whether a cell is allowed, snapping to the obstacle grid (14 columns, whole rows).
- Mouse: move to aim, left click to place, wheel or right click to rotate. Keyboard and gamepad work too.
- Blocks are placed one by one with an on-screen counter (2/4), undo and a final confirm.
- Hint panel with the controls; Esc opens the editor menu (continue / clear / game pause).
- Optional: save a layout (`LiveRecord`) and replay it later (`Replay`).
- Single player only. Runs that used the editor are not sent to the leaderboards. Do not play online with the mod installed.
- Chosen obstacle skin 1–11 is spawned on confirm (vanilla’s random decorative grass is omitted). Keys 2/3 and gamepad X/Y also cycle the skin while placing. `Debug.ProbeOnly=true` keeps vanilla random placement and only logs positions + prefab collider bounds (no live physics samples).
- Config master switch `Enabled=false` installs no patches.

## Requirements
- Tricky Towers on Steam for Windows (tested target: Steam build 4284942, Unity 5.5.1p3, 32-bit).
- BepInEx 5.4.23.6 **x86** (the game is 32-bit; the x64 build will not load). The Setup embeds this build.

## Install via Setup (recommended)
1. Close Tricky Towers.
2. Download the release zip, unpack it, run `TrickyTowersPuzzleEditor-Setup-<ver>.exe`.
3. Press **Install**. The Setup finds the game through Steam (all libraries) or lets you pick the folder with `TrickyTowers.exe`. It installs BepInEx x86 + the plugin (keeps an existing BepInEx and only updates the plugin). No admin rights unless the game folder is not writable.
4. Start the game through Steam. Check `BepInEx/LogOutput.log`.
5. Language follows Windows (Russian / English); override with `--lang ru` or `--lang en`.

This is an **early test build** — not yet verified in-game. If something breaks, send `BepInEx/LogOutput.log`.

## Manual install
1. Unzip `TrickyTowersPuzzleEditor-<ver>-with-BepInEx-5.4.23.6-x86.zip` into the game folder (next to `TrickyTowers.exe`), **or** install BepInEx x86 yourself and unzip the plugin-only zip under `BepInEx/plugins/`.
2. Start the game once and check `BepInEx/LogOutput.log`.
3. Optional config: `BepInEx/config/sergaris.trickytowers.puzzleeditor.cfg`.

## Uninstall
- Setup: run Setup.exe → **Uninstall** (removes only what that install added).
- Manual: delete `BepInEx/plugins/TrickyTowersPuzzleEditor`. To remove BepInEx fully: also delete `BepInEx/`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`.

## Controls
- Mouse: aim, LMB place, wheel / RMB rotate. Keyboard and gamepad (InControl) also work.
- Undo; N/4 counter; confirm. Esc: editor menu (continue / clear / game pause).
- Keys 2/3 and gamepad X/Y cycle skin 1–11 while placing.

## Known limits
- Endless Puzzle singleplayer only; online must stay vanilla.
- Early test build — not verified in the real game yet.
- Target Steam build 4284942 / Unity 5.5.1p3 Mono x86.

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

Мод на BepInEx 5 для **Tricky Towers** (Steam, Windows). В режиме **«Бесконечная головоломка»** (Puzzle Challenge) игра на каждом новом уровне ставит 4 блока-препятствия в случайные места. С этим модом **места выбираешь ты**: редактор расстановки прямо в игре с прозрачным предпросмотром, привязкой к сетке, управлением мышью, клавиатурой и геймпадом, отменой и подтверждением. Пока режим включён, случайных позиций препятствий нет.

> **Статус: v0.1.5 ранняя тестовая сборка — в реальной игре ещё не проверена.** Для друзей удобнее Setup.exe; баги — с `BepInEx/LogOutput.log`.

## Возможности
- Режим расстановки на каждом новом уровне: игра ждёт, пока ты поставишь блоки.
- Прозрачный предпросмотр показывает, можно ли ставить в клетку, и прилипает к сетке препятствий (14 колонок, целые ряды).
- Мышь: наводишь, левый клик ставит, колесо или правый клик поворачивает. Клавиатура и геймпад тоже работают.
- Блоки ставятся по одному со счётчиком на экране (2/4), с отменой и итоговым подтверждением.
- Панель подсказок с управлением; Esc открывает меню редактора (продолжить / очистить / пауза игры).
- Дополнительно: сохранить расстановку (`LiveRecord`) и повторить её позже (`Replay`).
- Только одиночная игра. Забеги с редактором не отправляются в таблицы рекордов. Не играй по сети с установленным модом.
- Выбранный скин препятствия 1–11 спавнится при подтверждении (случайная декоративная трава из ванили не добавляется). Клавиши 2/3 и X/Y на геймпаде тоже листают скин при расстановке. `Debug.ProbeOnly=true` оставляет ванильную случайную расстановку и только логирует позиции + bounds префаба (без живой физики в мире).
- Главный переключатель `Enabled=false` не ставит никаких патчей.

## Требования
- Tricky Towers в Steam для Windows (целевая версия: сборка Steam 4284942, Unity 5.5.1p3, 32 бита).
- BepInEx 5.4.23.6 **x86** (игра 32-битная; x64 не загрузится). Setup встраивает эту сборку.

## Установка через Setup (рекомендуется)
1. Закройте Tricky Towers.
2. Скачайте релизный zip, распакуйте, запустите `TrickyTowersPuzzleEditor-Setup-<ver>.exe`.
3. Нажмите **«Установить»**. Setup находит игру через Steam (все библиотеки) или даёт выбрать папку с `TrickyTowers.exe`. Ставит BepInEx x86 + плагин (если BepInEx уже есть — сохраняет его и обновляет только плагин). Права администратора нужны только если в папку игры нельзя писать.
4. Запустите игру через Steam. Проверьте `BepInEx/LogOutput.log`.
5. Язык — как у Windows (русский / английский); принудительно: `--lang ru` или `--lang en`.

Это **ранняя тестовая сборка** — в игре ещё не проверена. При проблемах пришлите `BepInEx/LogOutput.log`.

## Ручная установка
1. Распакуйте `TrickyTowersPuzzleEditor-<ver>-with-BepInEx-5.4.23.6-x86.zip` в папку игры (рядом с `TrickyTowers.exe`), **или** поставьте BepInEx x86 сами и распакуйте plugin-only zip в `BepInEx/plugins/`.
2. Запустите игру один раз и проверьте `BepInEx/LogOutput.log`.
3. Опциональный конфиг: `BepInEx/config/sergaris.trickytowers.puzzleeditor.cfg`.

## Удаление
- Setup: Setup.exe → **«Удалить»** (снимается только то, что поставила эта установка).
- Вручную: удалите `BepInEx/plugins/TrickyTowersPuzzleEditor`. Чтобы убрать BepInEx полностью: также `BepInEx/`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`.

## Управление
- Мышь: прицел, ЛКМ — поставить, колесо / ПКМ — поворот. Клавиатура и геймпад (InControl) тоже.
- Отмена; счётчик N/4; подтверждение. Esc: меню редактора (продолжить / очистить / пауза игры).
- Клавиши 2/3 и X/Y на геймпаде листают скин 1–11.

## Известные ограничения
- Только одиночный Endless Puzzle; онлайн должен оставаться ванильным.
- Ранняя тестовая сборка — в реальной игре ещё не проверена.
- Целевая сборка Steam 4284942 / Unity 5.5.1p3 Mono x86.

## Сборка из исходников
Нужны .NET SDK 8 или новее и python3. Сборок игры в репозитории нет; укажи путь к своей копии игры:

```bash
TT_GAME_MANAGED="/path/to/Tricky Towers/TrickyTowers_Data/Managed" ./build.sh
./tests/run_static_checks.sh
```

Скрипт скачивает BepInEx (с проверкой sha256), собирает плагин, Windows Setup.exe (на Linux CI через Windows targeting), ручные zip, проверяет встроенный BepInEx и печатает sha256.

## Лицензия
MIT, см. LICENSE. Сторонние компоненты — в THIRD-PARTY-NOTICES.md. Tricky Towers — товарный знак WeirdBeard; проект не связан с WeirdBeard и не одобрен ими.
