param([switch]$KeepSettings)
$ErrorActionPreference='Stop'
$root=Join-Path $env:LOCALAPPDATA 'Programs\Alice Connect'
if([IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') -ne [IO.Path]::GetFullPath($root).TrimEnd('\')){throw 'Uninstaller must be run from the installed application.'}
if((Get-Item -LiteralPath $root).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Installation directory is a link.'}
$exe=Join-Path $root 'AliceConnect.exe'
if(Get-Process AliceConnect -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe}){throw 'Close Alice Connect from the tray first.'}
$run='HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$v=(Get-ItemProperty $run -Name AliceConnect -ErrorAction SilentlyContinue).AliceConnect
if($v -and $v.StartsWith(('"'+$exe+'"'),[StringComparison]::OrdinalIgnoreCase)){Remove-ItemProperty $run -Name AliceConnect}
$w=New-Object -ComObject WScript.Shell
foreach($dir in @('Programs','DesktopDirectory')){
 $p=Join-Path ([Environment]::GetFolderPath($dir)) 'Alice Connect.lnk'
 if((Test-Path -LiteralPath $p) -and $w.CreateShortcut($p).TargetPath -eq $exe){Remove-Item -LiteralPath $p}
}
if(!$KeepSettings){Remove-Item 'HKCU:\Software\AliceConnect' -Recurse -ErrorAction SilentlyContinue}
Set-Location $env:TEMP
# Delete only files that belong to Alice Connect; leave unrelated files in place.
$known=@('AliceConnect.exe','NAudio.dll','MediaSession.ps1','README.md','Uninstall.cmd','Uninstall.ps1')
foreach($name in $known){$p=Join-Path $root $name;if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force}}
$tools=Join-Path $root 'tools'
if(Test-Path -LiteralPath $tools){
 if(!((Get-Item -LiteralPath $tools).Attributes -band [IO.FileAttributes]::ReparsePoint)){
  foreach($name in @('btaudio.exe','BluetoothDevicePairing.exe','BluetoothAudioSwitch-LICENSE.txt','BluetoothDevicePairing-LICENSE.txt','NAudio-LICENSE.txt')){$p=Join-Path $tools $name;if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force}}
  if(!(Get-ChildItem -LiteralPath $tools -Force)){Remove-Item -LiteralPath $tools}
 }
}
if(!(Get-ChildItem -LiteralPath $root -Force)){Remove-Item -LiteralPath $root}
else{Write-Host "Remaining files were preserved in $root"}
