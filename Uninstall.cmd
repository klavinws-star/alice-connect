@echo off
setlocal
choice /M "Remove Alice Connect? Exit Alice Connect from the tray first."
if errorlevel 2 exit /b
choice /M "Also remove saved settings"
if errorlevel 2 (set "KEEP=-KeepSettings") else (set "KEEP=")
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Uninstall.ps1" %KEEP%
if errorlevel 1 (echo Removal failed. & pause & exit /b 1)