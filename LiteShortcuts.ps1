param([switch]$Uninstall)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $MyInvocation.MyCommand.Path
$app=Join-Path $root 'AliceConnectLite.exe'
$desktop=[Environment]::GetFolderPath('DesktopDirectory')
$programs=[Environment]::GetFolderPath('Programs')
$names=@('Alice Connect Lite — подключить','Alice Connect Lite — трей','Alice Connect Lite — отключить','Alice Connect Lite — выбрать колонку')
$arguments=@('--connect','--tray','--disconnect','--choose')
if($Uninstall){
 foreach($folder in @($desktop,$programs)){foreach($n in $names){$link=Join-Path $folder ($n+'.lnk');if(Test-Path $link){$shell=New-Object -ComObject WScript.Shell;$s=$shell.CreateShortcut($link);if($s.TargetPath -eq $app){Remove-Item -LiteralPath $link}}}}
 $active=Get-Process AliceConnectLite -ErrorAction SilentlyContinue|Where-Object {$_.Path -eq $app};foreach($p in $active){Stop-Process -Id $p.Id}
 if(Test-Path $app){Start-Process $app -ArgumentList '--forget' -Wait}
 Write-Host 'Ярлыки и настройки удалены. Папку portable-версии можно удалить вручную.'
 return
}
if(!(Test-Path $app)){throw 'AliceConnectLite.exe не найден.'}
$shell=New-Object -ComObject WScript.Shell
for($i=0;$i -lt $names.Count;$i++){
 foreach($folder in @($programs)){ $link=$shell.CreateShortcut((Join-Path $folder ($names[$i]+'.lnk')));$link.TargetPath=$app;$link.Arguments=$arguments[$i];$link.WorkingDirectory=$root;$link.IconLocation=$app+',0';$link.Save() }
}
foreach($i in @(0,1)){
 $link=$shell.CreateShortcut((Join-Path $desktop ($names[$i]+'.lnk')));$link.TargetPath=$app;$link.Arguments=$arguments[$i];$link.WorkingDirectory=$root;$link.IconLocation=$app+',0';$link.Save()
}
Write-Host 'Готово. Запускайте Alice Connect Lite с рабочего стола или из меню Пуск.'
