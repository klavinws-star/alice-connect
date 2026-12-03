@echo off
setlocal
set "APP=%LOCALAPPDATA%\Programs\Alice Connect"
if /I not "%~dp0"=="%APP%\" exit /b 1
choice /M "Remove Alice Connect? Close the app first."
if errorlevel 2 exit /b
cd /d "%TEMP%"
del "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Alice Connect.lnk" 2>nul
rd /s /q "%APP%"
