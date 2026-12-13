@echo off
cd /d "%~dp0"

call build.bat nopause
if not exist "%~dp0focus-outlook.exe" (
  echo.
  echo install stopped, the build didnt work
  pause
  exit /b 1
)

reg add "HKCU\Software\Classes\olk" /ve /d "URL:Outlook Launcher" /f >nul
reg add "HKCU\Software\Classes\olk" /v "URL Protocol" /d "" /f >nul
reg add "HKCU\Software\Classes\olk\shell\open\command" /ve /d "wscript.exe \"%~dp0launch-outlook.vbs\" \"%%1\"" /f >nul

echo registered olk: links to %~dp0launch-outlook.vbs
echo.
echo next: set up firefox (see README)
pause
