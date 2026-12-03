param([ValidateSet('status','playpause','next','previous')][string]$Action='status',[switch]$Worker)
$ErrorActionPreference='Stop'
[Console]::OutputEncoding=[Text.Encoding]::UTF8
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null=[Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager,Windows.Media,ContentType=WindowsRuntime]
$null=[Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties,Windows.Media,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.IRandomAccessStreamWithContentType,Windows.Storage.Streams,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.DataReader,Windows.Storage.Streams,ContentType=WindowsRuntime]
$null=[Windows.Storage.Streams.IRandomAccessStream,Windows.Storage.Streams,ContentType=WindowsRuntime]
$asTask=[System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {$_.Name -eq 'AsTask' -and $_.IsGenericMethodDefinition -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation' + [char]96 + '1'} | Select-Object -First 1
function Await($operation,[type]$resultType){$task=$asTask.MakeGenericMethod($resultType).Invoke($null,@($operation));if(!$task.Wait(3500)){throw 'Media operation timed out'};return $task.Result}
Add-Type -AssemblyName System.Drawing
$script:coverKey='';$script:coverValue='';$script:coverAt=[DateTime]::MinValue
function Read-Session([string]$Action){
$manager=Await ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager]::RequestAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager])
$session=$manager.GetCurrentSession()
if(!$session){$script:coverKey='';$script:coverValue='';@{available=$false}|ConvertTo-Json -Compress;return}
if($Action -ne 'status'){
 $operation=switch($Action){'playpause'{$session.TryTogglePlayPauseAsync()};'next'{$session.TrySkipNextAsync()};'previous'{$session.TrySkipPreviousAsync()}}
 $ok=Await $operation ([bool])
 @{available=$true;accepted=$ok}|ConvertTo-Json -Compress
 return
}
$props=Await ($session.TryGetMediaPropertiesAsync()) ([Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties])
$info=$session.GetPlaybackInfo()
$key=(@($session.SourceAppUserModelId,$props.Title,$props.Artist,$props.AlbumTitle) | ConvertTo-Json -Compress)
$cover=''
if($Worker -and $key -eq $script:coverKey -and ([DateTime]::UtcNow-$script:coverAt).TotalSeconds -lt 25){$cover=$script:coverValue}else{
 if($props.Thumbnail){try{
 $stream=Await ($props.Thumbnail.OpenReadAsync()) ([Windows.Storage.Streams.IRandomAccessStreamWithContentType])
 try{if($stream.Size -le 1048576){$method=[System.IO.WindowsRuntimeStreamExtensions].GetMethods()|Where-Object {$_.Name -eq 'AsStream' -and $_.GetParameters().Count -eq 1}|Select-Object -First 1;$s=$method.Invoke($null,@($stream));try{$ms=New-Object IO.MemoryStream;try{$s.CopyTo($ms);$ms.Position=0;$im=[Drawing.Image]::FromStream($ms);try{$ratio=[Math]::Min(1.0,256.0/[Math]::Max($im.Width,$im.Height));$w=[Math]::Max(1,[int]($im.Width*$ratio));$h=[Math]::Max(1,[int]($im.Height*$ratio));$bmp=New-Object Drawing.Bitmap($w,$h);try{$g=[Drawing.Graphics]::FromImage($bmp);try{$g.InterpolationMode=[Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic;$g.DrawImage($im,0,0,$w,$h)}finally{$g.Dispose()};$encoded=New-Object IO.MemoryStream;try{$bmp.Save($encoded,[Drawing.Imaging.ImageFormat]::Jpeg);$cover=[Convert]::ToBase64String($encoded.ToArray())}finally{$encoded.Dispose()}}finally{$bmp.Dispose()}}finally{$im.Dispose()}}finally{$ms.Dispose()}}finally{$s.Dispose()}}}finally{try{$stream.Dispose()}catch{}}
 }catch{}}
 $script:coverKey=$key;$script:coverValue=$cover;$script:coverAt=[DateTime]::UtcNow
}
@{available=$true;title=$props.Title;artist=$props.Artist;album=$props.AlbumTitle;source=$session.SourceAppUserModelId;playing=($info.PlaybackStatus.ToString() -eq 'Playing');canToggle=$info.Controls.IsPlayPauseToggleEnabled;canNext=$info.Controls.IsNextEnabled;canPrevious=$info.Controls.IsPreviousEnabled;cover=$cover}|ConvertTo-Json -Compress

}
if($Worker){while($null -ne ($line=[Console]::ReadLine())){if($line -eq 'exit'){break};try{if($line -notin @('status','playpause','next','previous')){throw 'Invalid media command'};Read-Session $line}catch{@{available=$false;error=$_.Exception.Message}|ConvertTo-Json -Compress}}}else{Read-Session $Action}
