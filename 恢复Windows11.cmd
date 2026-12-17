@echo off
cd /d "%~dp0"
if exist "%~dp0dist\LunaShellXP.exe" start "" /wait "%~dp0dist\LunaShellXP.exe" --restore-windows11
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\restore-windows11.ps1"
echo.
pause
