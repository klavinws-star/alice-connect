@echo off
setlocal
set "APP=%LOCALAPPDATA%\Programs\Alice Connect"
if /I not "%~dp0"=="%APP%\" exit /b 1
choice /M "Remove Alice Connect? Close the app first."
if errorlevel 2 exit /b
cd /d "%TEMP%"
del "%APPDATA%\Microsoft\Windows\Start Menu\Programs\Alice Connect.lnk" 2>nul
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v AliceConnect /f >nul 2>nul
reg delete "HKCU\Software\AliceConnect" /f >nul 2>nul
powershell -NoProfile -Command "$p=Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Alice Connect.lnk'; if(Test-Path -LiteralPath $p){$w=New-Object -ComObject WScript.Shell; if($w.CreateShortcut($p).TargetPath -eq (Join-Path $env:LOCALAPPDATA 'Programs\Alice Connect\AliceConnect.exe')){Remove-Item -LiteralPath $p}}"
rd /s /q "%APP%"
