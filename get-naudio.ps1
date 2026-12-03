param([string]$Destination=(Join-Path $PSScriptRoot 'tools\naudio'))
$ErrorActionPreference='Stop'
$hash='BC4BACC3B8B28D898F1671B79F216CCA439F95EB60CD32D3E3ECAFBECAC42780'
$packageHash='E4A80EED41DAD794695F9C114432DE4667D20BDFA80825AA94D159708CF29217'
New-Item -ItemType Directory -Force $Destination|Out-Null
$target=Join-Path $Destination 'NAudio.dll'
if((Test-Path -LiteralPath $target) -and (Get-FileHash -LiteralPath $target).Hash -eq $hash){return}
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.IO.Compression.FileSystem
$tmp=Join-Path $Destination ([guid]::NewGuid().ToString('N')+'.zip')
$dll=$tmp+'.dll'
try {
 Invoke-WebRequest -UseBasicParsing 'https://api.nuget.org/v3-flatcontainer/naudio/1.10.0/naudio.1.10.0.nupkg' -OutFile $tmp -TimeoutSec 60
 if((Get-FileHash -LiteralPath $tmp).Hash -ne $packageHash){throw 'NAudio package hash mismatch'}
 $z=[IO.Compression.ZipFile]::OpenRead($tmp)
 try{[IO.Compression.ZipFileExtensions]::ExtractToFile($z.GetEntry('lib/net35/NAudio.dll'),$dll,$false)}finally{$z.Dispose()}
 if((Get-FileHash -LiteralPath $dll).Hash -ne $hash){throw 'NAudio DLL hash mismatch'}
 Move-Item -LiteralPath $dll -Destination $target -Force
}finally{foreach($p in @($tmp,$dll)){if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force}}}
