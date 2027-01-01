@echo off
cd /d "%~dp0.."
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:Indiana4.new.exe launcher\Launcher.cs launcher\Remaster.cs launcher\Compare.cs launcher\Lang.cs launcher\Theme.cs || exit /b 1
if exist Indiana4.exe del /q Indiana4.exe || exit /b 1
move /y Indiana4.new.exe Indiana4.exe >nul || exit /b 1
exit /b 0
