param([string]$Destination=(Join-Path $PSScriptRoot 'tools'))
$ErrorActionPreference='Stop'
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem
$deps=@(
 @{Name='btaudio.exe'; Url='https://github.com/chrispoulter/bluetooth-audio-switch/releases/download/v1.0.3/btaudio-1.0.3-win-x64.zip'; Sha='8A9428A45924D591CC8FE1546F814AF1BE263CD193CABCC45E53B345BAE8EABD'},
 @{Name='BluetoothDevicePairing.exe'; Url='https://github.com/PolarGoose/BluetoothDevicePairing/releases/download/v13.0/BluetoothDevicePairing.zip'; Sha='C0B1D81D2E67A07BCD76D25BA5B92DBD7B6215DC220ECB7642A8AB33AB5FE1B0'}
)
New-Item -ItemType Directory -Force $Destination|Out-Null
foreach($dep in $deps){
 $target=Join-Path $Destination $dep.Name
 if((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target).Hash -eq $dep.Sha){Write-Host "Verified $($dep.Name)";continue}
 $zip=Join-Path $Destination ([guid]::NewGuid().ToString('N')+'.zip')
 $tmp=Join-Path $Destination ([guid]::NewGuid().ToString('N')+'.tmp')
 try{
  Invoke-WebRequest -UseBasicParsing -Uri $dep.Url -OutFile $zip -TimeoutSec 120
  $archive=[IO.Compression.ZipFile]::OpenRead($zip)
  try{
   $entries=@($archive.Entries|Where-Object {$_.Name -eq $dep.Name})
   if($entries.Count -ne 1){throw "Expected exactly one $($dep.Name) in archive"}
   if($entries[0].Length -gt 150MB){throw 'Unexpected file size'}
   [IO.Compression.ZipFileExtensions]::ExtractToFile($entries[0],$tmp,$false)
  }finally{$archive.Dispose()}
  if((Get-FileHash -LiteralPath $tmp).Hash -ne $dep.Sha){throw "Dependency checksum mismatch: $($dep.Name); existing file not replaced"}
  Move-Item -LiteralPath $tmp -Destination $target -Force
  Write-Host "Downloaded and verified $($dep.Name)"
 }finally{foreach($p in @($zip,$tmp)){if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force}}}
}
