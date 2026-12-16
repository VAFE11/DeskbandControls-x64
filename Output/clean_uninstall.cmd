@echo off
rem Double-click launcher for clean_uninstall.ps1 (do not run as administrator)
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0clean_uninstall.ps1" %*
pause
