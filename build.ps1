param([string]$Tools=(Join-Path $PSScriptRoot 'tools'), [string]$Output='')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=if($Output){[IO.Path]::GetFullPath($Output)}else{Join-Path $root 'dist'}
$app=Join-Path $out 'Alice Connect'
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force "$app\tools" | Out-Null
& "$PSScriptRoot\get-naudio.ps1" -Destination "$Tools\naudio"
Copy-Item "$Tools\naudio\NAudio.dll" $app -Force
Copy-Item "$Tools\btaudio.exe","$Tools\BluetoothDevicePairing.exe" "$app\tools" -Force
Copy-Item "$PSScriptRoot\third-party\*" "$app\tools" -Force
Copy-Item "$PSScriptRoot\README.md","$PSScriptRoot\Uninstall.cmd","$PSScriptRoot\Uninstall.ps1","$PSScriptRoot\MediaSession.ps1" $app -Force
& $csc /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:Accessibility.dll /r:System.Web.Extensions.dll /r:"$app\NAudio.dll" /win32icon:"$PSScriptRoot\assets\app.ico" /resource:"$PSScriptRoot\assets\speaker.png,speaker.png" /resource:"$PSScriptRoot\assets\scene.png,scene.png" /resource:"$PSScriptRoot\assets\app-icon.png,brand.png" /out:"$app\AliceConnect.exe" "$PSScriptRoot\AliceConnect.cs" "$PSScriptRoot\Features.cs" "$PSScriptRoot\WindowsAudio.cs" "$PSScriptRoot\SmoothSlider.cs" "$PSScriptRoot\QuickActions.cs" "$PSScriptRoot\StudioModes.cs" "$PSScriptRoot\MediaFeatures.cs" "$PSScriptRoot\Polish.cs" "$PSScriptRoot\TrayFlyout.cs" "$PSScriptRoot\Stability.cs" "$PSScriptRoot\InlinePlayer.cs" "$PSScriptRoot\WideScene.cs" "$PSScriptRoot\CaptionBar.cs" "$PSScriptRoot\TrayWaves.cs" "$PSScriptRoot\MusicSignal.cs" "$PSScriptRoot\WindowMotion.cs" "$PSScriptRoot\AudioRecovery.cs" "$PSScriptRoot\MusicWidget.cs" "$PSScriptRoot\WidgetStyles.cs" "$PSScriptRoot\TrayGeometry.cs" "$PSScriptRoot\FluidBackdrop.cs" "$PSScriptRoot\SharedMusicSignal.cs" "$PSScriptRoot\MediaWorker.cs" "$PSScriptRoot\GpuBackdrop.cs"
if($LASTEXITCODE -ne 0){throw 'App compilation failed'}
$t=Start-Process "$app\AliceConnect.exe" -ArgumentList '--self-test' -Wait -PassThru
if($t.ExitCode -ne 0){throw 'Self-test failed'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=Join-Path $out 'AliceConnect-Portable-x64.zip'
if(Test-Path $zip){Remove-Item $zip}
[IO.Compression.ZipFile]::CreateFromDirectory($app,$zip,[IO.Compression.CompressionLevel]::Fastest,$false)
& $csc /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll /win32icon:"$PSScriptRoot\assets\app.ico" /resource:"$zip,payload.zip" /out:"$out\AliceConnect-Setup-x64.exe" "$PSScriptRoot\Setup.cs" "$PSScriptRoot\InstallFiles.cs"
if($LASTEXITCODE -ne 0){throw 'Setup compilation failed'}
Get-FileHash "$out\AliceConnect-Setup-x64.exe",$zip | ForEach-Object {"$($_.Hash.ToLower())  $([IO.Path]::GetFileName($_.Path))"} | Set-Content "$out\SHA256SUMS.txt" -Encoding ASCII
