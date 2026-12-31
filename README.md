# scummvm-remaster

ScummVM 2026.4.0에 한글 폰트, 업스케일, 음악 설정을 얹은 실행 환경이다.

검증된 게임은 **인디아나 존스: 아틀란티스의 운명** 하나다. 다른 게임은 일반 ScummVM처럼 추가해서 실행하면 된다. 다른 게임은 아직 시험하지 않았다. 문제가 있으면 이슈로 남겨 달라.

## 게임 파일

이 저장소에는 롬, 게임 데이터, 한글패치 파일, 세이브가 없다. **롬은 알아서 구한다.** 합법적으로 가진 파일만 쓴다.

인디 4:

1. 한글판 데이터를 `games/atlantis-ko/`에 넣는다. `ATLANTIS.000`이 보여야 한다.
2. 영어판은 `games/atlantis-en/`에 넣는다.
3. 원본 한글 폰트를 쓰려면 한글판 폴더의 `korean01.fnt`, `korean02.fnt`가 필요하다. 그 파일은 배포하지 않는다.

다른 게임은 `run-scummvm.cmd`로 패치된 ScummVM을 연 다음, 공식 ScummVM과 같이 게임 폴더를 추가한다.

## 빌드

Windows, MSYS2 UCRT64, .NET Framework 4 csc 기준이다.

```bash
bash tools/build_engine.sh
```

스크립트는 ScummVM `v2026.4.0`을 받아 `patches/scummvm-2026.4.0-remaster.patch`를 적용하고 `engine-rm/scummvm.exe`를 만든다. 엔진 DLL은 빌드 환경의 MSYS2에서 같이 복사해야 한다.

런처:

```bat
launcher\build.cmd
Indiana4.exe
```

미리 구운 한글 폰트는 `fonts/`에 있다. 다시 구울 때:

```bat
python tools\bake_fonts.py
```

## 기능

- 자막 갈무리 11 Bold, 동작 갈무리 9. Noto Serif KR, 함렛도 고를 수 있다.
- 글자만 업스케일, 픽셀 유지, 픽셀 보정, 리마스터, CRT, AI 업스케일.
- 실행 중 설정 창. F7로 다시 연다.
- FluidSynth + GeneralUser GS / MuseScore General. 파트별 악기 변경.
- 인디 4 한글·영어 프로필과 기존 세이브 가져오기.

## 에셋 교체

다시 그린 그림으로 캐릭터를 바꾸는 작업은 하지 않았다. 다만 교체 코어는 남겨 두었다. `assets/indy/`에 인덱스와 8배 PNG가 있으면 인디 위에 덮어 그린다. 없으면 원본 그림이다. 구현 주석은 패치의 `engines/scumm/remaster_indy.cpp`에 있다. 이후 계획은 `TODO.md`.

## 라이선스

자체 코드와 ScummVM 패치는 GPL-3.0이다. 글꼴, 사운드폰트, 모델, 런타임은 각자 라이선스를 따른다. `NOTICE.md`를 본다.

게임 이름과 그림의 권리는 원 권리자에게 있다. 이 저장소는 LucasArts, Disney, ScummVM 팀과 무관하다.
