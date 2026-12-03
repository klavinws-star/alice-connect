param([switch]$RemoveSettings,[switch]$Silent)
$ErrorActionPreference='Stop'
$root=Join-Path $env:LOCALAPPDATA 'Programs\Alice Connect Lite'
if([IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') -ne [IO.Path]::GetFullPath($root).TrimEnd('\')){throw 'Запустите удаление установленной версии.'}
if((Get-Item -LiteralPath $root).Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Папка установки является ссылкой.'}
$exe=Join-Path $root 'AliceConnectLite.exe'
if(Get-Process AliceConnectLite -ErrorAction SilentlyContinue|Where-Object {$_.Path -eq $exe}){throw 'Сначала выйдите из Alice Connect Lite в трее.'}
Add-Type -AssemblyName System.Windows.Forms
if(!$Silent -and [Windows.Forms.MessageBox]::Show('Удалить Alice Connect Lite? Полная версия останется без изменений.','Alice Connect Lite','YesNo','Question') -ne 'Yes'){return}
$w=New-Object -ComObject WScript.Shell
try{
 foreach($dir in @('Programs','DesktopDirectory')){
  foreach($name in @('подключить','трей','отключить','выбрать колонку')){
   $link=Join-Path ([Environment]::GetFolderPath($dir)) ("Alice Connect Lite — "+$name+".lnk")
   if(Test-Path -LiteralPath $link){$s=$w.CreateShortcut($link);try{if($s.TargetPath -eq $exe){Remove-Item -LiteralPath $link}}finally{[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($s)}}
  }
 }
}finally{[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($w)}
$key='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\AliceConnectLite'
if(Test-Path $key){Remove-Item -LiteralPath $key -ErrorAction Stop}
if($RemoveSettings -and (Test-Path 'HKCU:\Software\AliceConnectLite')){Remove-Item -LiteralPath 'HKCU:\Software\AliceConnectLite'}
Set-Location $env:TEMP
foreach($name in @('AliceConnectLite.exe','README.md','BluetoothAudioSwitch-LICENSE.txt','Uninstall-Lite.ps1')){
 $p=Join-Path $root $name
 if(Test-Path -LiteralPath $p){Remove-Item -LiteralPath $p -Force}
}
if(!(Get-ChildItem -LiteralPath $root -Force)){Remove-Item -LiteralPath $root}
if(!$Silent){[void][Windows.Forms.MessageBox]::Show('Alice Connect Lite удалён. Настройки выбора колонки сохранены, если не было указано их удаление.','Alice Connect Lite')}
