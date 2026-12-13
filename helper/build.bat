@echo off
cd /d "%~dp0"
taskkill /im focus-outlook.exe /f >nul 2>&1
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /r:System.Windows.Forms.dll /out:"%~dp0focus-outlook.exe" "%~dp0focus-outlook.cs"
if errorlevel 1 (
  echo.
  echo build failed
) else (
  echo built focus-outlook.exe
)
if "%1"=="" pause
