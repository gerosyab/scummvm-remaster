# scummvm-remaster

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
[![ScummVM](https://img.shields.io/badge/ScummVM-2026.4.0-informational.svg)](https://www.scummvm.org/)
[![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20macOS%20%7C%20Linux-lightgrey.svg)](#requirements)

scummvm-remaster runs classic adventures through ScummVM and adds a launcher for Korean fonts, upscaling, and music. The game executable is patched ScummVM 2026.4.0. This repository adds the patch, launcher, fonts, shaders, and soundfonts.

The tested game is *Indiana Jones and the Fate of Atlantis* (1992), Korean and English editions. Other ScummVM games can be added the usual way, but they have not been tested. Please report problems in [Issues](https://github.com/gerosyab/scummvm-remaster/issues).

This repository does not include game data. Use a copy of the game files you already own. The Windows package is on [Releases](https://github.com/gerosyab/scummvm-remaster/releases). macOS and Linux builds are produced from the same source.

![Korean subtitles with the Galmuri font](docs/images/play-korean.png)

Korean documentation is in [README.md](README.md). The launcher and settings window can switch between Korean and English.

## What changes

The patched ScummVM build runs the game instead of the original DOS executable or the old Korean patch executable. On Windows, `Indiana4.exe` handles edition choice, continue, saves, and settings. On macOS and Linux, `indiana4.sh` does the same with a Python launcher.

| Item | Details |
| --- | --- |
| Play | ScummVM SCUMM engine, plus `run-scummvm.cmd` / `run-scummvm.sh` for other games |
| Language | Korean or English in the launcher and settings window. The choice is stored in `profiles/ui.ini` |
| Fonts | Separate subtitle and verb fonts. Defaults are Galmuri 11 Bold and Galmuri 9 |
| Picture | Original, text only, keep pixels, pixel polish, remaster, CRT, and AI upscaling |
| Compare | In-game split view, original on the left and upscale on the right |
| Music | AdLib, MT-32, or FluidSynth soundfonts |
| Saves | Separate Korean and English profiles. Old Korean `atlantis.s??` saves are imported on first launch |

Redrawn character art is not included. The overlay path is still in the patch. See [assets/README.md](assets/README.md).

## Screenshots

The launcher language menu is in the upper right. The settings window uses the cream background and dark red buttons from ScummVM's default theme.

![English launcher](docs/images/launcher-en.png)

![English settings](docs/images/settings-en.png)

![English music settings](docs/images/settings-music-en.png)

Upscale comparisons and font samples are in the [Korean README](README.md#스크린샷).

## Requirements

- Windows 10 or later, macOS, or Linux
- Prebuilt packages do not need a compiler. The macOS and Linux launcher needs Python 3 with tkinter
- Building from source needs Git, a C++ compiler, SDL2, FreeType, FluidSynth, and PNG. Windows builds use MSYS2 UCRT64
- The Windows launcher builds with .NET Framework 4 `csc.exe`
- AI upscaling uses DirectML on Windows, and ONNX Runtime on Apple Silicon and Linux. Shader upscaling, fonts, and music still work without it. ONNX Runtime 1.24 does not publish an Intel Mac package
- Indiana Jones and the Fate of Atlantis data files. This repository does not provide them

The Git repository does not contain the engine executable or `Indiana4.exe`. Download a prebuilt archive from [Releases](https://github.com/gerosyab/scummvm-remaster/releases).

## Quick start

Using a prebuilt package:

1. Download the archive from [Releases](https://github.com/gerosyab/scummvm-remaster/releases). The prebuilt package currently published there is the Windows file `scummvm-remaster-windows-x64.zip`. On macOS and Linux, build the engine from the same source with `bash tools/build_engine.sh`, then run `./indiana4.sh`.
2. Extract it.
3. Put the game files in place:
   - Korean edition: `games/atlantis-ko/`
   - English edition: `games/atlantis-en/`
4. Run `Indiana4.exe` on Windows, or `./indiana4.sh` on macOS and Linux. Choose the display language, choose an edition, then press **New game** or **Continue**.

Building from source:

```bash
git clone https://github.com/gerosyab/scummvm-remaster.git
cd scummvm-remaster
bash tools/build_engine.sh
```

On Windows, also build the launcher:

```bat
launcher\build.cmd
```

Then add the game files and start the launcher.

## Game files

Use only game data you legally own. The setup expects the CD talkie release.

Typical Korean files:

- `ATLANTIS.000`
- `ATLANTIS.001`
- speech and music data files, if your copy has them

The English edition uses the same names. `ATLANTIS.EXE` and the old Korean patch executable are not required.

The original Korean font option needs `korean01.fnt` and `korean02.fnt` in the Korean game folder. Those files come from the game data and are not in this repository. Galmuri and serif fonts still work without them.

The launcher looks in this order:

| Edition | Default | Fallback |
| --- | --- | --- |
| Korean | `games/atlantis-ko/` | `Indiana4K_Win/` next to the launcher |
| English | `games/atlantis-en/` | `Indiana_Jones_and_the_Fate_of_Atlantis_1992/indy4/` |

## Saves

Saves are stored in the profile folders, not in the game folder.

- Korean: `profiles/ko/saves/`
- English: `profiles/en/saves/`

On the first Korean launch, old `atlantis.s??` files in the game folder are copied into `profiles/ko/saves/`. The original files are left in place. Imported saves show as `Imported save (2019)` when the launcher is in English. Slot 0 is ScummVM autosave, so imported saves start at slot 1.

## Display and upscaling

Change upscaling in **Remaster settings**, or with `F7` while the game is running. Saving keeps the choice for the next launch. If the game is already running, the change applies immediately.

| Setting | What it does | Included |
| --- | --- | --- |
| Original | Scale without an upscaler | Yes |
| Text only | Keep background and character pixels, draw text at high resolution | Yes |
| Keep pixels (MMPX) | Enlarge while keeping pixel edges | Yes |
| Pixel polish (ScaleFX) | Smooth pixel shapes a little more | Yes |
| Remaster | Default candidate for outlines and texture | Yes |
| Remaster soft | A lighter remaster | Yes |
| CRT | Scanline picture | Yes |
| Anime4K, FSRCNN, Real-ESRGAN lite | Real-time AI | Yes |
| Real-ESRGAN, PixelPerfect, Dedither AI | Heavier AI | Yes |
| 4x-UltraSharp, Fatal Pixels | Non-commercial models, not included | No |
| Magpie, Lossless Scaling | External programs, Windows only | No |

## Fonts

| Use | Default | Other choices |
| --- | --- | --- |
| Subtitles | Galmuri 11 Bold | Noto Serif KR, Hahmlet, Galmuri 9, original Korean font |
| Verbs and menus | Galmuri 9 | Noto Serif KR, Hahmlet, Galmuri 11 Bold, original Korean font |

## Music

- **SoundFont instruments**: FluidSynth
- **Roland MT-32**
- **Original AdLib**

Included soundfonts:

- `GeneralUser-GS.sf2`
- `MuseScore_General.sf3`

The Windows settings window can also change instruments per part. The macOS and Linux launcher currently exposes the music engine, upscaler, and fonts.

## Keys

| Key | Action |
| --- | --- |
| `F5` | ScummVM menu |
| `F7` | Remaster settings |
| `F9` | Next upscaler |
| `Shift+F9` | Previous upscaler |
| `F10` | Side-by-side compare |
| `[` `]` | Move the compare split |
| `F11` | Toggle upscale |
| `Alt+Enter` | Full screen |

## Other games

For a game other than Indiana Jones 4, start `run-scummvm.cmd` or `run-scummvm.sh` and add the game folder the same way as stock ScummVM. This path is untested.

## Build from source

`tools/build_engine.sh` works on Windows, macOS, and Linux. It enables only the SCUMM engine, FluidSynth, and PNG.

Linux needs development packages such as `libsdl2-dev`, `libfreetype6-dev`, and `libfluidsynth-dev`. macOS needs Homebrew `sdl2`, `freetype`, and `fluid-synth`.

```bash
bash tools/fetch_ort.sh
bash tools/build_engine.sh
bash tools/rmai/build.sh
```

Windows also needs:

```bat
launcher\build.cmd
```

## Known limits

- Only Indiana Jones 4 has been tested.
- The Git repository contains source and redistributable data. Prebuilt engines and launchers are published on Releases.
- The macOS and Linux launcher does not yet include the Windows music-part editor or the comparison window.
- The Intel Mac package does not include AI upscaling, because ONNX Runtime 1.24 has no Intel Mac build.
- Character redraws are not included.
- 4x-UltraSharp, Fatal Pixels, recorded comparison audio, and fonts baked from the original Korean game font are omitted for license and copyright reasons.

## License

The launcher, tools, and ScummVM changes are [GPL-3.0](LICENSE). ScummVM itself is copyright the ScummVM team.

Fonts, soundfonts, ONNX models, runtimes, and shaders keep their own licenses. See [NOTICE.md](NOTICE.md) and [models/SOURCES.md](models/SOURCES.md).

Indiana Jones, Fate of Atlantis, LucasArts, Disney, and ScummVM are trademarks of their respective owners. This repository is not affiliated with them.
