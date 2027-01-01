# scummvm-remaster

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
[![ScummVM](https://img.shields.io/badge/ScummVM-2026.4.0-informational.svg)](https://www.scummvm.org/)
[![Platform](https://img.shields.io/badge/platform-Windows%20%7C%20macOS%20%7C%20Linux-lightgrey.svg)](#요구-사항)

ScummVM으로 고전 어드벤처를 실행하면서, 한글 글꼴·화면 업스케일·음악을 따로 고를 수 있게 한 프로젝트입니다. 게임 실행 파일 자체는 ScummVM이고, 이 저장소는 그 위에 패치와 런처, 글꼴, 셰이더, 사운드폰트를 얹습니다. Windows, macOS, Linux용 미리 빌드한 파일은 [Releases](https://github.com/gerosyab/scummvm-remaster/releases)에 있습니다.

검증한 게임은 **인디아나 존스: 아틀란티스의 운명**(1992) 한글판과 영어판입니다. 다른 ScummVM 게임은 공식 ScummVM과 같은 방식으로 추가해 실행할 수 있게 열어 두었지만, 아직 시험하지 않았습니다. 문제가 있으면 [이슈](https://github.com/gerosyab/scummvm-remaster/issues)로 알려 주세요.

이 저장소에는 게임 데이터가 없습니다. ScummVM과 같이, 이미 가지고 있는 게임 파일로만 실행합니다.

![한글 자막과 갈무리 글꼴로 실행한 화면](docs/images/play-korean.png)

영어 문서는 [README.en.md](README.en.md)에 있습니다. 런처와 설정 창은 한국어와 영어를 고를 수 있습니다.

## 목차

- [무엇이 달라지나](#무엇이-달라지나)
- [스크린샷](#스크린샷)
- [요구 사항](#요구-사항)
- [빠른 시작](#빠른-시작)
- [게임 파일](#게임-파일)
- [세이브](#세이브)
- [화면과 업스케일](#화면과-업스케일)
- [글꼴](#글꼴)
- [음악](#음악)
- [단축키](#단축키)
- [다른 게임](#다른-게임)
- [소스에서 빌드](#소스에서-빌드)
- [폴더 구조](#폴더-구조)
- [문제 해결](#문제-해결)
- [버그 보고](#버그-보고)
- [알려진 제한](#알려진-제한)
- [라이선스](#라이선스)

## 무엇이 달라지나

원본 DOS 실행 파일이나 예전 한글패치 실행 파일 대신, 패치한 ScummVM 2026.4.0이 게임을 돌립니다. Windows 런처 `Indiana4.exe`와 macOS·Linux용 `indiana4.sh`는 한글판·영어판 선택, 이어하기, 세이브 목록, 설정 창, 표시 언어를 담당합니다.

| 항목 | 내용 |
| --- | --- |
| 실행 | ScummVM SCUMM 엔진. 인디 4 전용 런처와, 다른 게임용 `run-scummvm.cmd` / `run-scummvm.sh` |
| 언어 | 런처와 설정 창에서 한국어·영어. 고른 언어는 `profiles/ui.ini`에 남음 |
| 한글 | 자막과 동사 메뉴 글꼴을 분리. 기본값은 자막 갈무리 11 Bold, 메뉴 갈무리 9 |
| 화면 | 원본, 글자만 고해상도, 픽셀 유지, 픽셀 보정, 리마스터, CRT, AI 업스케일 |
| 비교 | 게임 안에서 왼쪽 원본 / 오른쪽 업스케일. 별도 비교 창에서 모델별 결과도 봄 |
| 음악 | AdLib, MT-32, FluidSynth 사운드폰트. 파트별 악기와 음량 |
| 세이브 | 한글판·영어판 프로필 분리. 예전 한글판 `atlantis.s??` 세이브를 처음 실행 때 가져옴 |

캐릭터 그림을 다시 그려 바꾸는 작업은 이 공개본에 들어 있지 않습니다. 나중에 그림을 넣을 수 있는 덮어쓰기 경로만 남겨 두었습니다. [에셋 교체](#에셋-교체)를 보세요.

## 스크린샷

아래 화면은 이 프로젝트로 실행한 인디아나 존스 4입니다. 게임 그림의 권리는 원 권리자에게 있습니다.

### 업스케일 방식

같은 장면을 방식만 바꿔 자른 비교입니다. 왼쪽 위부터 원본에 가까운 확대, 픽셀 유지, 픽셀 보정, 리마스터, 리마스터 소프트, CRT입니다.

![업스케일 방식 비교](docs/images/upscale-modes.png)

게임 중에는 `F10`으로 왼쪽 원본, 오른쪽 현재 업스케일을 나란히 볼 수 있습니다. `[` 와 `]` 로 경계를 옮깁니다.

![리마스터 좌우 비교](docs/images/compare-split.png)

![Real-ESRGAN 좌우 비교](docs/images/compare-realesrgan.png)

설정 창의 **모델별 결과 비교 보기**는 한 장면을 여러 방식으로 미리 계산해 보여 줍니다. 아래 격자에는 저장소에 넣지 않은 모델과 외부 프로그램 결과도 같이 있습니다. 공개 저장소에 들어 있는 AI 모델은 [화면과 업스케일](#화면과-업스케일) 표를 보세요.

![모델별 업스케일 비교](docs/images/ai-models.png)

![업스케일 비교 창](docs/images/compare-viewer.png)

AI 업스케일은 배경을 매끈하게 만들지만, 작은 얼굴은 쉽게 뭉개집니다. **캐릭터·얼굴은 원본 픽셀로 유지**를 켜면 배경만 업스케일하고, 사람 그림은 원본 픽셀을 다시 올립니다.

| 얼굴이 뭉개진 결과 | 캐릭터 픽셀을 유지한 결과 |
| --- | --- |
| ![얼굴이 뭉개진 AI 업스케일](docs/images/face-smeared.png) | ![캐릭터 원본 픽셀을 유지한 업스케일](docs/images/face-kept.png) |

배경 픽셀은 그대로 두고 글자만 고해상도로 그리는 모드도 있습니다.

![글자만 고해상도로 그린 화면](docs/images/text-only.png)

### 글꼴

예전 한글패치 글꼴, 같은 크기의 갈무리 9, 자막용 갈무리 11 Bold입니다.

![한글 글꼴 비교](docs/images/font-compare.png)

자막만 명조로 바꾼 화면과, 동사 메뉴 글꼴을 바꾼 화면입니다.

![명조 자막](docs/images/serif-subtitle.png)

![동작 메뉴 글꼴 비교](docs/images/ui-fonts.png)

### 런처와 설정

런처 오른쪽 위에서 한국어와 English를 고릅니다. 설정 창은 ScummVM 기본 테마와 같은 크림색 바탕과 짙은 붉은 버튼을 씁니다.

![한국어 런처](docs/images/launcher.png)

![영어 런처](docs/images/launcher-en.png)

![화면과 글꼴 설정](docs/images/settings-display.png)

![영어 설정 창](docs/images/settings-en.png)

![음악 설정](docs/images/settings-music.png)

![영어 음악 설정](docs/images/settings-music-en.png)

## 요구 사항

- Windows 10 이상, macOS, 또는 Linux
- 미리 빌드한 파일을 쓰면 컴파일러는 필요 없습니다. macOS·Linux 런처는 Python 3와 tkinter가 필요합니다.
- 직접 빌드하는 경우: Git, C++ 컴파일러, SDL2, FreeType, FluidSynth, PNG. Windows는 [MSYS2](https://www.msys2.org/) UCRT64를 씁니다.
- Windows 런처 빌드: .NET Framework 4의 `csc.exe`. 보통 `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`에 있습니다.
- AI 업스케일: Windows는 DirectML GPU, macOS Apple Silicon과 Linux는 ONNX Runtime. 없어도 셰이더 업스케일과 글꼴, 음악은 동작합니다. Intel Mac용 ONNX Runtime 공식 패키지는 1.24에 없습니다.
- 인디아나 존스 4 데이터 파일. 이 저장소는 게임 파일을 제공하지 않습니다.

Git 저장소에는 엔진 실행 파일과 `Indiana4.exe`가 없습니다. 바로 실행하려면 [Releases](https://github.com/gerosyab/scummvm-remaster/releases)의 압축 파일을 받으세요.

## 빠른 시작

미리 빌드한 파일을 쓰는 경우:

1. [Releases](https://github.com/gerosyab/scummvm-remaster/releases)에서 운영체제에 맞는 압축 파일을 받습니다.
   - Windows: `scummvm-remaster-windows-x64.zip`
   - Linux: `scummvm-remaster-linux-x64.tar.gz`
   - macOS Apple Silicon: `scummvm-remaster-macos-arm64.tar.gz`
   - macOS Intel: `scummvm-remaster-macos-x64.tar.gz`
2. 압축을 풉니다.
3. 게임 파일을 넣습니다. 자세한 내용은 [게임 파일](#게임-파일)을 보세요.
   - 한글판: `games/atlantis-ko/`
   - 영어판: `games/atlantis-en/`
4. Windows는 `Indiana4.exe`, macOS와 Linux는 `./indiana4.sh`를 실행합니다. 오른쪽 위에서 표시 언어를 고르고, 한글판이나 영어판을 고른 뒤 **새 게임** 또는 **이어하기**를 누릅니다.

소스에서 직접 빌드하는 경우:

1. 이 저장소를 받습니다.

```bash
git clone https://github.com/gerosyab/scummvm-remaster.git
cd scummvm-remaster
```

2. 패치 엔진을 빌드합니다. Windows는 MSYS2 UCRT64 셸에서 실행합니다.

```bash
bash tools/build_engine.sh
```

3. Windows 런처는 명령 프롬프트에서 빌드합니다. macOS와 Linux는 Python 런처를 그대로 씁니다.

```bat
launcher\build.cmd
```

4. 게임 파일을 넣은 뒤 런처를 실행합니다.

이미 빌드된 엔진이 `engine-rm`에 있으면 2번은 건너뛰어도 됩니다.

## 게임 파일

ScummVM과 같은 전제입니다. 합법적으로 가지고 있는 게임 데이터만 사용하세요. CD 토키 버전을 기준으로 맞춰 두었습니다.

한글판에서 보통 필요한 파일은 다음과 같습니다.

- `ATLANTIS.000`
- `ATLANTIS.001`
- 음성·음악용 데이터 파일이 원본에 있으면 같이 둡니다.

영어판도 같은 파일 이름을 씁니다. 실행 파일 `ATLANTIS.EXE`나 예전 한글패치 실행 파일은 필요 없습니다.

원본 한글 글꼴을 설정에서 고르려면 한글판 폴더에 `korean01.fnt`, `korean02.fnt`가 있어야 합니다. 그 파일은 게임 데이터에서 나온 것이라 이 저장소에 넣지 않았습니다. 없어도 갈무리·명조 글꼴로는 플레이할 수 있습니다.

런처는 아래 위치를 순서대로 찾습니다.

| 판 | 기본 위치 | 대체 위치 |
| --- | --- | --- |
| 한글판 | `games\atlantis-ko\` | 저장소 바로 옆이 아니라, 실행 파일 기준 `Indiana4K_Win\` |
| 영어판 | `games\atlantis-en\` | `Indiana_Jones_and_the_Fate_of_Atlantis_1992\indy4\` |

폴더를 통째로 옮긴 뒤에도 설정 파일의 게임 경로와 세이브 경로는 다시 맞춥니다.

## 세이브

세이브는 게임 폴더가 아니라 프로필 폴더에 쌓입니다.

- 한글판: `profiles\ko\saves\`
- 영어판: `profiles\en\saves\`

한글판을 처음 실행하면, 게임 폴더에 예전 세이브 `atlantis.s00` 같은 파일이 있을 때 `profiles\ko\saves\`로 가져옵니다. 원본 파일은 지우지 않습니다. 가져온 세이브 이름은 `기존 세이브 (2019)`로 보입니다. 슬롯 0은 ScummVM 자동 저장에 쓰이므로, 가져온 세이브는 1번부터 들어갑니다.

런처에서 세이브를 고른 뒤 **선택한 세이브 불러오기**를 누르거나, 목록을 더블클릭하면 그 지점부터 시작합니다. **이어하기**는 목록의 첫 세이브를 불러옵니다.

게임이 비정상 종료되면 실행 직전 세이브 사본과 로그가 `profiles\<판>\sessions\`에 남습니다.

## 화면과 업스케일

기본 화면은 창 모드이고, 원본 비율을 유지한 채 모니터에 맞게 커집니다. 업스케일은 런처의 **리마스터 설정**이나 게임 중 `F7`에서 바꿉니다. 저장하면 다음 실행에도 유지되고, 게임이 켜져 있으면 바로 반영됩니다.

| 설정 이름 | 하는 일 | 저장소에 포함 |
| --- | --- | --- |
| 원본 | 업스케일 없이 확대 | 예 |
| 글자만 (배경 원본) | 배경과 캐릭터는 원본 픽셀, 글자만 고해상도 | 예 |
| 픽셀 유지 (MMPX) | 픽셀 경계를 살리는 확대 | 예 |
| 픽셀 보정 (ScaleFX) | 픽셀 형태를 조금 더 다듬음 | 예 |
| 리마스터 | 윤곽과 질감을 다듬는 기본 후보 | 예 |
| 리마스터 소프트 | 리마스터보다 약한 보정 | 예 |
| CRT | 주사선이 있는 화면 | 예 |
| Anime4K, FSRCNN, Real-ESRGAN 경량 | DirectML로 돌리는 실시간 AI | 예 |
| Real-ESRGAN, PixelPerfect, 디더링 제거 AI | 더 무거운 AI. 움직이는 동안 일부 영역이 잠시 원본으로 보일 수 있음 | 예 |
| 4x-UltraSharp, Fatal Pixels | 비상업 라이선스라 파일을 넣지 않음 | 아니오 |
| Magpie, Lossless Scaling | 외부 프로그램. 게임 창을 작게 띄운 뒤 그쪽에서 확대 | 아니오 |

UltraSharp나 Fatal Pixels를 개인적으로 쓰려면 `models\ultrasharp.onnx`, `models\fatalpixels.onnx`로 두면 목록에서 고를 수 있습니다. 이 저장소는 그 파일을 배포하지 않습니다.

**시작할 때 좌우 비교 모드 켜기**를 켜면 게임 시작부터 원본과 업스케일을 같이 봅니다. 비교 창은 현재 장면을 캡처한 뒤 방식별 결과를 보여 줍니다.

## 글꼴

자막과 동사·메뉴 글꼴을 따로 고릅니다. 글자는 게임 배경과 별도 층에 그리므로, 배경을 픽셀 그대로 두어도 한글을 더 크게 볼 수 있습니다.

| 용도 | 기본값 | 다른 선택 |
| --- | --- | --- |
| 자막 | 갈무리 11 Bold | Noto Serif KR, 함렛, 갈무리 9, 원본 한글 폰트 |
| 동작·메뉴 | 갈무리 9 | Noto Serif KR, 함렛, 갈무리 11 Bold, 원본 한글 폰트 |

미리 구운 글꼴은 `fonts\`에 있습니다. 원본 TTF/BDF에서 다시 구울 때만 Python이 필요합니다.

```bat
python tools\bake_fonts.py
```

## 음악

음악 엔진은 세 가지입니다.

- **실제 악기 (사운드폰트)**: FluidSynth. 기본으로 쓰기 좋은 쪽입니다.
- **롤랜드 MT-32**
- **원본 애드립**

사운드폰트는 두 개를 넣었습니다.

- `GeneralUser-GS.sf2`: 따뜻한 음색
- `MuseScore_General.sf3`: 선명한 음색

편곡 프리셋은 오케스트라, 어쿠스틱 원곡, 실내악, 1930년대 재즈, 시네마틱, 민속 탐험입니다. 프리셋을 고른 뒤에도 현악, 금관, 목관, 베이스 같은 파트마다 악기와 음량을 바꿀 수 있습니다. 드럼 세트, 잔향, 전체 출력도 설정 창에 있습니다.

설정 창의 **비교 음원** 탭은 같은 곡을 엔진별로 들어 보기 위한 자리입니다. 게임에서 녹음한 음원은 저작권 때문에 저장소에 넣지 않았습니다.

## 단축키

게임 창이 앞에 있을 때 동작합니다. ScummVM 본래의 메뉴 키는 그대로입니다.

| 키 | 동작 |
| --- | --- |
| `F5` | ScummVM 메뉴 |
| `F7` | 리마스터 설정 창 |
| `F9` | 다음 업스케일 |
| `Shift+F9` | 이전 업스케일 |
| `F10` | 좌우 비교. 왼쪽 원본, 오른쪽 업스케일 |
| `[` `]` | 비교 경계 이동 |
| `F11` | 업스케일 켜기/끄기 |
| `Alt+Enter` | 전체 화면. ScummVM 기본 동작 |

## 다른 게임

인디 4가 아닌 게임은 `run-scummvm.cmd`로 패치된 ScummVM을 연 다음, 공식 ScummVM과 같이 **게임 추가**로 데이터 폴더를 지정하면 됩니다. 파일 하나가 아니라 폴더를 고릅니다.

이 경로는 아직 시험하지 않았습니다. 인디 4 런처의 한글 글꼴, 업스케일 설정, 세이브 가져오기는 다른 게임에 자동으로 적용되지 않습니다. 실행 문제나 화면 문제는 [이슈 #1](https://github.com/gerosyab/scummvm-remaster/issues/1)이나 새 이슈로 남겨 주세요.

## 소스에서 빌드

`tools/build_engine.sh`는 Windows, macOS, Linux에서 같습니다. ScummVM 전체 엔진을 켜지 않고 SCUMM, FluidSynth, PNG만 켭니다. Linux는 `libsdl2-dev`, `libfreetype6-dev`, `libfluidsynth-dev` 같은 개발 패키지가 필요하고, macOS는 Homebrew의 `sdl2`, `freetype`, `fluid-synth`가 필요합니다.

### 엔진

```bash
bash tools/build_engine.sh
```

스크립트가 하는 일:

1. `.tools\scummvm`이 없으면 `v2026.4.0`을 얕게 클론합니다.
2. 작업 트리를 되돌린 뒤 `patches\scummvm-2026.4.0-remaster.patch`를 적용합니다.
3. `configure --disable-all-engines --enable-engine=scumm --enable-fluidsynth --enable-png` 후 빌드합니다.
4. Windows는 `engine-rm/scummvm.exe`와 UCRT64 DLL을, macOS와 Linux는 `engine-rm/scummvm` 또는 `scummvm.app`을 넣습니다.

ScummVM 소스를 다른 곳에 이미 받아 두었다면 `SCUMMVM_SRC`로 지정할 수 있습니다.

```bash
SCUMMVM_SRC=/e/src/scummvm bash tools/build_engine.sh
```

Windows 빌드가 끝나면 `engine-rm/scummvm.exe`와 DLL이 같이 있어야 합니다. `scummvm.exe`만 있고 DLL이 없으면 Windows가 필요한 DLL을 찾지 못합니다.

### 런처

```bat
launcher\build.cmd
```

결과는 저장소 루트의 `Indiana4.exe`입니다. 런처는 `engine-rm\scummvm.exe`를 먼저 찾고, 없으면 `engine\scummvm.exe`를 찾습니다. macOS와 Linux는 `python3 launcher/remaster_launcher.py` 또는 `./indiana4.sh`를 씁니다.

### AI 런타임

Windows용 `models/rmai.dll`, ONNX Runtime, DirectML은 저장소에 들어 있습니다. 다시 빌드하거나 macOS·Linux 런타임을 만들 때는 아래를 실행합니다.

```bash
bash tools/fetch_ort.sh
bash tools/rmai/build.sh
```

## 폴더 구조

```text
scummvm-remaster/
  Indiana4.exe              Windows 런처. 빌드하거나 릴리스에 들어 있음
  indiana4.sh               macOS·Linux 런처
  run-scummvm.cmd           다른 게임용 ScummVM 실행
  run-scummvm.sh            macOS·Linux에서 다른 게임 실행
  engine-rm/                패치한 ScummVM. 빌드하거나 릴리스에 들어 있음
  games/atlantis-ko/        한글판 데이터. 직접 넣음
  games/atlantis-en/        영어판 데이터. 직접 넣음
  profiles/                 설정과 세이브. 실행 후 생김
  fonts/                    미리 구운 한글 글꼴
  shaders/                  업스케일·CRT 셰이더
  models/                   AI 모델과 DirectML 런타임
  soundfonts/               GeneralUser GS, MuseScore General
  patches/                  ScummVM 2026.4.0용 패치
  launcher/                 런처 소스
  tools/                    엔진 빌드, 글꼴 굽기, 모델 변환
  assets/indy/              선택 사항. 다시 그린 인디 그림
  docs/images/              README 스크린샷
```

패치가 엔진에 더하는 파일은 대략 다음과 같습니다.

- `common/remaster.cpp`, `common/remaster.h`: 업스케일, 비교, 설정 반영
- `engines/scumm/remaster_text.cpp`: 한글 글꼴 층
- `engines/scumm/remaster_indy.cpp`: 인디 그림 덮어쓰기. 파일이 없으면 원본을 그림

## 에셋 교체

`assets\indy\`에 인덱스와 원본의 8배 RGBA PNG가 있으면, 엔진이 인디 코스튬 위에 그 그림을 덮어 그립니다. 파일이 없으면 원본 스프라이트를 그대로 씁니다. 이 저장소는 다시 그린 캐릭터 그림을 배포하지 않습니다.

형식과 제한은 [assets/README.md](assets/README.md)에 있습니다. 구현은 패치 안의 `engines/scumm/remaster_indy.cpp`입니다. 다른 게임으로 넓히는 계획은 [TODO.md](TODO.md)에만 적어 두었습니다.

## 문제 해결

**`ScummVM 실행 파일이 없어`**  
`engine-rm\scummvm.exe`가 없습니다. [소스에서 빌드](#소스에서-빌드)를 먼저 하세요.

**게임을 시작하자마자 DLL 오류가 난다**  
`engine-rm`에 `SDL2.dll`, `libfluidsynth-3.dll` 같은 런타임 DLL이 없습니다. 빌드 스크립트를 다시 실행하거나, MSYS2 UCRT64의 `bin`에서 빠진 DLL을 복사하세요.

**`게임 파일이 없어`**  
해당 판의 폴더에 `ATLANTIS.000`이 있는지 확인하세요. 파일 하나를 고르는 방식이 아니라, 데이터 파일이 들어 있는 폴더가 맞아야 합니다.

**런처에 한글판이나 영어판이 안 보인다**  
그 판의 `ATLANTIS.000`을 찾지 못한 상태입니다. 한쪽만 넣었다면 목록에도 그쪽만 나옵니다.

**한글이 네모로 나오거나 예전 글꼴로 보인다**  
`fonts\`에 `galmuri11b.rmf` 등이 있는지 보세요. 원본 한글 폰트를 골랐는데 `korean01.fnt`가 없으면 그 선택지는 쓸 수 없습니다.

**AI 업스케일이 목록에 있어도 화면이 안 바뀐다**  
`models\rmai.dll`, `onnxruntime.dll`, `DirectML.dll`이 있는지, GPU 드라이버가 DirectML을 지원하는지 확인하세요. 우선 리마스터나 픽셀 유지로 바꿔 보면 엔진 패치가 적용됐는지 가를 수 있습니다.

**사운드폰트 음악이 안 난다**  
엔진을 `--enable-fluidsynth`로 빌드했는지, `soundfonts\`에 sf2/sf3가 있는지 확인하세요. 설정이 원본 애드립이면 사운드폰트를 쓰지 않습니다.

**예전 세이브가 안 보인다**  
가져오기는 한글판 게임 폴더의 `atlantis.s??`만 대상으로 합니다. 이미 `profiles\ko\legacy\`가 있으면 다시 가져오지 않습니다. 세이브 파일을 직접 넣으려면 `profiles\ko\saves\`를 보세요.

## 버그 보고

[GitHub Issues](https://github.com/gerosyab/scummvm-remaster/issues)에 남겨 주세요. 가능하면 아래를 적어 주세요.

- 게임 이름과 언어. 인디 4인지, 다른 게임인지
- Windows 버전
- 업스케일, 글꼴, 음악 설정
- 재현 순서
- 스크린샷
- `profiles\<판>\sessions\` 아래 로그. 세이브 파일은 개인 진행이 들어 있으니, 올려도 되는 경우에만 첨부하세요

인디 4의 세 경로를 이 공개 빌드로 다시 끝까지 확인하지는 않았습니다. 특정 장면에서 진행이 막히면 그 장면과 직전 세이브를 기준으로 알려 주세요.

## 알려진 제한

- 시험한 게임은 인디아나 존스 4뿐입니다.
- Git 저장소는 소스와 재배포 가능한 데이터만 담습니다. 미리 빌드한 엔진과 런처는 Releases에 올립니다.
- macOS·Linux 런처는 Windows 설정 창의 음악 파트 편집과 비교 창을 아직 그대로 옮기지 않았습니다. 업스케일, 글꼴, 음악 엔진은 고를 수 있습니다.
- Intel Mac 릴리스는 ONNX Runtime 공식 패키지가 없어 AI 업스케일을 넣지 않습니다.
- 캐릭터 재작화 그림은 들어 있지 않습니다.
- 4x-UltraSharp, Fatal Pixels, 게임에서 녹음한 비교 음원, 원본 한글 폰트에서 구운 파일은 라이선스와 저작권 때문에 빠져 있습니다.
- Magpie와 Lossless Scaling은 별도 설치가 필요합니다.
- 무거운 AI 모델은 장면이 바뀔 때 잠깐 원본 해상도로 보일 수 있습니다.
- 한글 번역 편집, Special Edition 방식의 UI는 아직 없습니다.

## 라이선스

이 프로젝트의 런처, 도구, ScummVM 수정분은 [GPL-3.0](LICENSE)입니다. ScummVM 본체의 저작권은 ScummVM 팀에 있습니다.

함께 배포하는 글꼴, 사운드폰트, ONNX 모델, 런타임, 셰이더는 각자 라이선스를 따릅니다. 목록은 [NOTICE.md](NOTICE.md)와 [models/SOURCES.md](models/SOURCES.md)에 있습니다.

인디아나 존스, Fate of Atlantis, LucasArts, Disney, ScummVM 이름은 각 권리자의 것입니다. 이 저장소는 그들과 관련이 없습니다.

## English

The English documentation is in [README.en.md](README.en.md).
