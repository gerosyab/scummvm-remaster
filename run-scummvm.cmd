@echo off
REM Other ScummVM games: same as stock ScummVM, using the patched engine.
set ROOT=%~dp0
if not exist "%ROOT%engine-rm\scummvm.exe" (
  echo Build the patched engine first. See README.md
  exit /b 1
)
if not exist "%ROOT%profiles\generic" mkdir "%ROOT%profiles\generic"
if not exist "%ROOT%profiles\generic\saves" mkdir "%ROOT%profiles\generic\saves"
if not exist "%ROOT%profiles\generic\scummvm.ini" (
  >"%ROOT%profiles\generic\scummvm.ini" echo [scummvm]
  >>"%ROOT%profiles\generic\scummvm.ini" echo gui_language=ko_KR
  >>"%ROOT%profiles\generic\scummvm.ini" echo savepath=%ROOT%profiles\generic\saves
)
start "" "%ROOT%engine-rm\scummvm.exe" --config="%ROOT%profiles\generic\scummvm.ini" --savepath="%ROOT%profiles\generic\saves"
