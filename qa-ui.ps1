param([string]$Exe,[string]$Out)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
$a=[Reflection.Assembly]::LoadFile($Exe)
$app=$a.GetType('App')
$f=[Reflection.BindingFlags]'Instance,NonPublic'
$sf=[Reflection.BindingFlags]'Static,NonPublic'
$app.GetField('previewRendering',$sf).SetValue($null,$true)
$obj=$app.GetConstructor($f,$null,[type[]]@([bool]),$null).Invoke(@($false))
function Field($n){$app.GetField($n,$f)}
function Value($n){(Field $n).GetValue($obj)}
function Pump([int]$ms){$w=[Diagnostics.Stopwatch]::StartNew();while($w.ElapsedMilliseconds -lt $ms){[Windows.Forms.Application]::DoEvents();Start-Sleep -Milliseconds 10}}
$fly=$null
try{
 foreach($n in @('activationTimer','monitorTimer','studioTimer','peakTimer')){(Value $n).Stop()}
 (Field 'busy').SetValue($obj,$true)
 $d=[Activator]::CreateInstance($app.GetNestedType('Device',[Reflection.BindingFlags]'NonPublic'),$true)
 $d.GetType().GetField('Name').SetValue($d,'Яндекс Станция')
 $d.GetType().GetField('Kind').SetValue($d,'Audio')
 $d.GetType().GetField('State').SetValue($d,'Connected')
 $picker=Value 'list'
 $picker.GetType().GetField('Items').GetValue($picker).Add($d)
 $picker.GetType().GetProperty('SelectedIndex').SetValue($picker,0,$null)
 (Field 'busy').SetValue($obj,$false)
 (Field 'endpointId').SetValue($obj,'demo-endpoint')
 (Field 'volumeValue').SetValue($obj,65)
 $obj.ShowInTaskbar=$false;$obj.Opacity=0;$obj.Location=New-Object Drawing.Point(-10000,-10000)
 $obj.Show()
 for($i=0;$i -lt 12;$i++){
  $compact=($i%2 -eq 1)
  (Field 'compact').SetValue($obj,$compact)
  $app.GetMethod('LayoutExtras',$f).Invoke($obj,@())|Out-Null
  $app.GetMethod('ApplyTheme',$f).Invoke($obj,@(($i%4 -lt 2)))|Out-Null
  Pump 30
  $want=if($compact){New-Object Drawing.Size(446,426)}else{New-Object Drawing.Size(900,506)}
  if($obj.ClientSize -ne $want){throw 'Layout size drift'}
 }
 '12 layout/theme cycles OK'
 $type=$app.GetNestedType('TrayFlyout',[Reflection.BindingFlags]'NonPublic')
 $fly=[Activator]::CreateInstance($type,@($obj))
 $work=New-Object Drawing.Rectangle(-12000,-12000,1920,1040)
 $anchor=New-Object Drawing.Point(-10130,-10940)
 $show=$type.GetMethod('ShowPanel')
 $hide=$type.GetMethod('HidePanel',[type[]]@())
 for($i=0;$i -lt 5;$i++){
  $show.Invoke($fly,@($work,$anchor));Pump 300
  if(!$fly.Visible -or [math]::Abs($fly.Opacity-1) -gt .02){throw 'Flyout did not settle'}
  $hide.Invoke($fly,@());Pump 250
  if($fly.Visible){throw 'Flyout not hidden'}
 }
 '5 flyout open/hide animation cycles OK'
 $show.Invoke($fly,@($work,$anchor));Pump 300
 $bmp=New-Object Drawing.Bitmap($fly.Width,$fly.Height)
 try{$fly.DrawToBitmap($bmp,(New-Object Drawing.Rectangle(0,0,$fly.Width,$fly.Height)));$bmp.Save((Join-Path $Out 'tray.png'),[Drawing.Imaging.ImageFormat]::Png)}finally{$bmp.Dispose()}
 $hide.Invoke($fly,@());Pump 250
}finally{if($fly){$fly.Dispose()};$obj.Dispose()}
