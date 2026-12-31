# 에셋 교체 코어

엔진은 `assets/indy/`에 8배 RGBA PNG와 `index.txt`가 있으면 인디 코스튬 위에 덮어 그린다. 파일이 없으면 원본 그림을 그대로 쓴다.

이 저장소는 다시 그린 캐릭터 그림을 넣지 않는다. 교체 훅만 남겨 두었다. 구현은 `patches/scummvm-2026.4.0-remaster.patch`의 `engines/scumm/remaster_indy.cpp`를 본다.

다른 게임·다른 캐릭터용 로더는 아직 없다. 계획만 `TODO.md`에 있다.
