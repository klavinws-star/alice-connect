param([string]$Output=(Join-Path (Split-Path $PSScriptRoot -Parent) 'lite-1.0.0'))
$ErrorActionPreference='Stop'
$app=Join-Path $Output 'Alice Connect Lite'
New-Item -ItemType Directory -Force "$app\tools"|Out-Null
Copy-Item "$PSScriptRoot\tools\btaudio.exe","$PSScriptRoot\third-party\BluetoothAudioSwitch-LICENSE.txt" "$app\tools" -Force
Copy-Item "$PSScriptRoot\LiteShortcuts.ps1" $app -Force
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:"$PSScriptRoot\assets\app.ico" /out:"$app\AliceConnectLite.exe" "$PSScriptRoot\AliceConnectLite.cs"
if($LASTEXITCODE -ne 0){throw 'Lite compile failed'}
Copy-Item "$PSScriptRoot\README-Lite.md" "$app\README.md" -Force
foreach($item in @(@('Создать ярлыки.cmd',''),@('Удалить ярлыки.cmd',' -Uninstall'))){$line='powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0LiteShortcuts.ps1"'+$item[1];[IO.File]::WriteAllText((Join-Path $app $item[0]),"@echo off`r`n$line`r`npause`r`n",[Text.Encoding]::ASCII)}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=Join-Path $Output 'AliceConnect-Lite-x64.zip'
if(Test-Path $zip){Remove-Item -LiteralPath $zip}
[IO.Compression.ZipFile]::CreateFromDirectory($app,$zip,[IO.Compression.CompressionLevel]::Fastest,$false)
Get-FileHash $zip | ForEach-Object {"$($_.Hash.ToLower())  $([IO.Path]::GetFileName($_.Path))"} | Set-Content (Join-Path $Output 'SHA256SUMS.txt') -Encoding ASCII