# Windows' own media controls, the same ones as the keys on a keyboard.   media.ps1 list|play|pause|restart|next|previous
# Works with whatever is playing: YouTube Music, Spotify, a browser tab and most other apps
param([string]$do='list')
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$M=[Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager,Windows.Media.Control,ContentType=WindowsRuntime]
$P=[Windows.Media.Control.GlobalSystemMediaTransportControlsSessionMediaProperties,Windows.Media.Control,ContentType=WindowsRuntime]
$as=([System.WindowsRuntimeSystemExtensions].GetMethods()|?{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0]
function Wait-Op($o,$t){$k=$as.MakeGenericMethod($t).Invoke($null,@($o));$null=$k.Wait(5000);$k.Result}
$all=@((Wait-Op ($M::RequestAsync()) $M).GetSessions())
if($do -ne 'list'){
  $app=$all|select -Last 1
  $on=$all|?{"$($_.GetPlaybackInfo().PlaybackStatus)" -eq 'Playing'}|select -First 1
  $s=if($do -eq 'play'){$app}elseif($on){$on}else{$app}
  if(-not $s){'nothing to control';exit 1}
  $r=switch($do){'play'{$s.TryPlayAsync()}'pause'{$s.TryPauseAsync()}'next'{$s.TrySkipNextAsync()}'restart'{$null=Wait-Op ($s.TryChangePlaybackPositionAsync(0)) ([bool]);$s.TryPlayAsync()}'previous'{$s.TrySkipPreviousAsync()}}
  "$do accepted: $(Wait-Op $r ([bool]))"; Start-Sleep -Milliseconds 900 }
if($do -eq 'restart'){"position now: $($s.GetTimelineProperties().Position)"}
foreach($s in $all){ $i=Wait-Op ($s.TryGetMediaPropertiesAsync()) $P; "$($s.SourceAppUserModelId.Split('_')[0]) | $($i.Title) | $($i.Artist) | $($s.GetPlaybackInfo().PlaybackStatus)" }
