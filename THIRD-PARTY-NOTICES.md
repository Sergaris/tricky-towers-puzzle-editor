# Third-party notices

| Component | Use | License |
| --- | --- | --- |
| [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.6 (x86) | mod loader; referenced at build time; bundled in the Setup.exe embed, the optional "with-BepInEx" zip, and installed into the game folder when no usable BepInEx is present | Upstream project: **LGPL-2.1**. The official `BepInEx_win_x86_5.4.23.6.zip` redistributable also ships `BepInEx-MIT.txt` / `HarmonyX-MIT.txt` — see `LICENSES/` |
| [HarmonyX](https://github.com/BepInEx/HarmonyX) (0Harmony.dll shipped with BepInEx) | runtime method patching; referenced at build time | MIT — `LICENSES/HarmonyX-MIT.txt` |

## BepInEx (LGPL-2.1 notice)

BepInEx is free software: you can redistribute it and/or modify it under the terms of the
GNU Lesser General Public License as published by the Free Software Foundation, either
version 2.1 of the License, or (at your option) any later version.

This program (Tricky Towers Puzzle Editor) is a separate work that loads as a BepInEx plugin.
The BepInEx binaries redistributed with this project remain under their upstream licenses.
Source for BepInEx: https://github.com/BepInEx/BepInEx

A copy of the license text shipped inside the official BepInEx redistributable zip is also
included under `LICENSES/BepInEx-MIT.txt` (as published by upstream in that zip).

Acknowledgement: [foxmadnes/tricky-multiplayer-plus](https://github.com/foxmadnes/tricky-multiplayer-plus) (MIT) showed that
Tricky Towers can be modded with BepInEx 5 + Harmony and targets .NET 3.5. No code from it is included in this project.

Tricky Towers and its assemblies are © WeirdBeard and are **not** part of this repository. You need your own copy of the game to build.
