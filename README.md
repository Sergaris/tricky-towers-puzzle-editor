# Tricky Towers Puzzle Editor

A BepInEx 5 mod for **Tricky Towers** (Steam, Windows). In **Endless Puzzle** ("Puzzle Challenge") the game drops 4 obstacle blocks at random spots on every level-up. With this mod **you decide where they go**: an in-game placement editor with a ghost preview, grid snapping, mouse, keyboard and gamepad controls, undo and a confirm step. No randomness in obstacle positions while the mode is on.

> **Status: work in progress, not tested in the game yet.** Version 0.0.1 is a skeleton that only loads and writes diagnostic lines to the BepInEx log. There are no releases yet.

## Planned features
- Placement mode on every level-up: the game waits until you have placed the blocks.
- Ghost preview that shows whether a cell is allowed, snapping to the obstacle grid (14 columns, whole rows).
- Mouse: move to aim, left click to place, wheel or right click to rotate. Keyboard and gamepad work too.
- Blocks are placed one by one with an on-screen counter (2/4), undo and a final confirm.
- Hint panel with the controls.
- Optional: save a layout and replay it later.
- Single player only. Runs that used the editor are not sent to the leaderboards. Do not play online with the mod installed.

## Requirements
- Tricky Towers on Steam for Windows (tested target: Steam build 4284942, Unity 5.5.1p3, 32-bit).
- BepInEx 5.4.23.6 **x86** (the game is 32-bit; the x64 build will not load).

## Installation
1. Download BepInEx_win_x86_5.4.23.6.zip from the BepInEx releases page and unzip it into the game folder, next to TrickyTowers.exe.
2. Put the plugin folder into BepInEx/plugins/ inside the game folder.
3. Start the game once and check BepInEx/LogOutput.log for a line saying the plugin was loaded.

## Removal
Delete BepInEx/plugins/TrickyTowersPuzzleEditor. To remove BepInEx completely, also delete the BepInEx folder, winhttp.dll, doorstop_config.ini and .doorstop_version from the game folder.

## Building from source
You need the .NET SDK 6 or newer, python3 and curl. The game's assemblies are not included in this repository; point the build at your own copy of the game:

```bash
TT_GAME_MANAGED="/path/to/Tricky Towers/TrickyTowers_Data/Managed" ./build.sh
```

The script downloads BepInEx, checks its checksum, compiles the plugin and writes zip files to artifacts/.

## License
MIT, see LICENSE. Third-party components are listed in THIRD-PARTY-NOTICES.md. Tricky Towers is a trademark of WeirdBeard; this project is not affiliated with or endorsed by WeirdBeard.

---

# Tricky Towers Puzzle Editor

Мод на BepInEx 5 для **Tricky Towers** (Steam, Windows). В режиме **«Бесконечная головоломка»** (Puzzle Challenge) игра на каждом новом уровне ставит 4 блока-препятствия в случайные места. С этим модом **места выбираешь ты**: редактор расстановки прямо в игре с прозрачным предпросмотром, привязкой к сетке, управлением мышью, клавиатурой и геймпадом, отменой и подтверждением. Пока режим включён, случайных позиций препятствий нет.

> **Статус: в разработке, в игре ещё не проверялся.** Версия 0.0.1 — заготовка, которая только загружается и пишет служебные строки в журнал BepInEx. Релизов пока нет.

## Что планируется
- Режим расстановки на каждом новом уровне: игра ждёт, пока ты поставишь блоки.
- Прозрачный предпросмотр показывает, можно ли ставить в клетку, и прилипает к сетке препятствий (14 колонок, целые ряды).
- Мышь: наводишь, левый клик ставит, колесо или правый клик поворачивает. Клавиатура и геймпад тоже работают.
- Блоки ставятся по одному со счётчиком на экране (2/4), с отменой и итоговым подтверждением.
- Панель подсказок с управлением.
- Дополнительно: сохранить расстановку и повторить её позже.
- Только одиночная игра. Забеги с редактором не отправляются в таблицы рекордов. Не играй по сети с установленным модом.

## Требования
- Tricky Towers в Steam для Windows (целевая версия: сборка Steam 4284942, Unity 5.5.1p3, 32 бита).
- BepInEx 5.4.23.6 **x86** (игра 32-битная, сборка x64 не загрузится).

## Установка
1. Скачай BepInEx_win_x86_5.4.23.6.zip со страницы релизов BepInEx и распакуй в папку игры, рядом с TrickyTowers.exe.
2. Положи папку плагина в BepInEx/plugins/ внутри папки игры.
3. Запусти игру один раз и проверь в BepInEx/LogOutput.log строку о том, что плагин загружен.

## Удаление
Удали BepInEx/plugins/TrickyTowersPuzzleEditor. Чтобы убрать BepInEx полностью, удали ещё папку BepInEx, winhttp.dll, doorstop_config.ini и .doorstop_version из папки игры.

## Сборка из исходников
Нужны .NET SDK 6 или новее, python3 и curl. Сборок игры в репозитории нет; укажи путь к своей копии игры:

```bash
TT_GAME_MANAGED="/path/to/Tricky Towers/TrickyTowers_Data/Managed" ./build.sh
```

Скрипт скачивает BepInEx, сверяет контрольную сумму, собирает плагин и кладёт zip-архивы в artifacts/.

## Лицензия
MIT, см. LICENSE. Сторонние компоненты перечислены в THIRD-PARTY-NOTICES.md. Tricky Towers — товарный знак WeirdBeard; проект не связан с WeirdBeard и не одобрен ею.
