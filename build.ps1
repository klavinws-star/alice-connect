param([string]$Tools=(Join-Path $PSScriptRoot 'tools'), [string]$Output='')
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$out=if($Output){[IO.Path]::GetFullPath($Output)}else{Join-Path $root 'dist'}
$app=Join-Path $out 'Alice Connect'
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
New-Item -ItemType Directory -Force "$app\tools" | Out-Null
& "$PSScriptRoot\src\get-naudio.ps1" -Destination "$Tools\naudio"
Copy-Item "$Tools\naudio\NAudio.dll" $app -Force
Copy-Item "$Tools\btaudio.exe","$Tools\BluetoothDevicePairing.exe" "$app\tools" -Force
Copy-Item "$PSScriptRoot\src\third-party\*" "$app\tools" -Force
Copy-Item "$PSScriptRoot\src\README-Full.md" "$app\README.md" -Force
Copy-Item "$PSScriptRoot\src\Uninstall.cmd","$PSScriptRoot\src\Uninstall.ps1","$PSScriptRoot\src\MediaSession.ps1" $app -Force
& $csc /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll /r:Accessibility.dll /r:System.Web.Extensions.dll /r:"$app\NAudio.dll" /win32icon:"$PSScriptRoot\src\assets\app.ico" /resource:"$PSScriptRoot\src\assets\speaker.png,speaker.png" /resource:"$PSScriptRoot\src\assets\scene.png,scene.png" /resource:"$PSScriptRoot\src\assets\app-icon.png,brand.png" /out:"$app\AliceConnect.exe" "$PSScriptRoot\src\AliceConnect.cs" "$PSScriptRoot\src\Features.cs" "$PSScriptRoot\src\WindowsAudio.cs" "$PSScriptRoot\src\SmoothSlider.cs" "$PSScriptRoot\src\QuickActions.cs" "$PSScriptRoot\src\StudioModes.cs" "$PSScriptRoot\src\MediaFeatures.cs" "$PSScriptRoot\src\Polish.cs" "$PSScriptRoot\src\TrayFlyout.cs" "$PSScriptRoot\src\Stability.cs" "$PSScriptRoot\src\InlinePlayer.cs" "$PSScriptRoot\src\WideScene.cs" "$PSScriptRoot\src\CaptionBar.cs" "$PSScriptRoot\src\TrayWaves.cs" "$PSScriptRoot\src\MusicSignal.cs" "$PSScriptRoot\src\WindowMotion.cs" "$PSScriptRoot\src\AudioRecovery.cs" "$PSScriptRoot\src\MusicWidget.cs" "$PSScriptRoot\src\WidgetStyles.cs" "$PSScriptRoot\src\TrayGeometry.cs" "$PSScriptRoot\src\FluidBackdrop.cs" "$PSScriptRoot\src\SharedMusicSignal.cs" "$PSScriptRoot\src\MediaWorker.cs" "$PSScriptRoot\src\GpuBackdrop.cs" "$PSScriptRoot\src\FrameScheduler.cs"
if($LASTEXITCODE -ne 0){throw 'App compilation failed'}
$t=Start-Process "$app\AliceConnect.exe" -ArgumentList '--self-test' -Wait -PassThru
if($t.ExitCode -ne 0){throw 'Self-test failed'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=Join-Path $out 'AliceConnect-Portable-x64.zip'
if(Test-Path $zip){Remove-Item $zip}
[IO.Compression.ZipFile]::CreateFromDirectory($app,$zip,[IO.Compression.CompressionLevel]::Fastest,$false)
& $csc /nologo /target:winexe /platform:x64 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Microsoft.CSharp.dll /win32icon:"$PSScriptRoot\src\assets\app.ico" /resource:"$zip,payload.zip" /out:"$out\AliceConnect-Setup-x64.exe" "$PSScriptRoot\src\Setup.cs" "$PSScriptRoot\src\InstallFiles.cs"
if($LASTEXITCODE -ne 0){throw 'Setup compilation failed'}
Get-FileHash "$out\AliceConnect-Setup-x64.exe",$zip | ForEach-Object {"$($_.Hash.ToLower())  $([IO.Path]::GetFileName($_.Path))"} | Set-Content "$out\SHA256SUMS.txt" -Encoding ASCII
