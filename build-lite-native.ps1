param([string]$Output=(Join-Path (Split-Path $PSScriptRoot -Parent) 'lite-1.1.0'))
$ErrorActionPreference='Stop'
$app=Join-Path $Output 'Alice Connect Lite'
New-Item -ItemType Directory -Force $app|Out-Null
if(Test-Path (Join-Path $app 'tools')){throw 'Use a fresh output directory for native Lite.'}
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
& $csc /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:"$PSScriptRoot\assets\app.ico" /out:"$app\AliceConnectLite.exe" "$PSScriptRoot\AliceConnectLite.cs" "$PSScriptRoot\LiteBluetooth.cs" "$PSScriptRoot\LiteCoreAudio.cs"
if($LASTEXITCODE){throw 'Lite compile failed'}
Copy-Item "$PSScriptRoot\README-Lite.md" "$app\README.md" -Force
Copy-Item "$PSScriptRoot\third-party\BluetoothAudioSwitch-LICENSE.txt","$PSScriptRoot\LiteShortcuts.ps1","$PSScriptRoot\Uninstall-Lite.ps1" $app -Force
foreach($item in @(@('Создать ярлыки.cmd',''),@('Удалить ярлыки.cmd',' -Uninstall'))){$line='powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0LiteShortcuts.ps1"'+$item[1];@('@echo off',$line,'pause')|Set-Content (Join-Path $app $item[0]) -Encoding ASCII}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=Join-Path $Output 'AliceConnect-Lite-x64.zip'
if(Test-Path $zip){Remove-Item -LiteralPath $zip}
[IO.Compression.ZipFile]::CreateFromDirectory($app,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
$setup=Join-Path $Output 'AliceConnect-Lite-Setup-x64.exe'
& $csc /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /win32icon:"$PSScriptRoot\assets\app.ico" /resource:"$zip,payload.zip" /out:"$setup" "$PSScriptRoot\LiteSetup.cs"
if($LASTEXITCODE){throw 'Lite installer compile failed'}
foreach($exe in @("$app\AliceConnectLite.exe",$setup)){$t=Start-Process $exe -ArgumentList '--self-test' -Wait -PassThru;if($t.ExitCode){throw "Self-test failed: $exe ($($t.ExitCode))"}}
Get-FileHash $zip,$setup | ForEach-Object {"$($_.Hash.ToLower())  $([IO.Path]::GetFileName($_.Path))"} | Set-Content (Join-Path $Output 'SHA256SUMS.txt') -Encoding ASCII
