@echo off
taskkill /im focus-outlook.exe /f >nul 2>&1
reg delete "HKCU\Software\Classes\olk" /f >nul 2>&1
echo removed the olk: link handler and stopped the helper
echo you can delete this folder now
pause
