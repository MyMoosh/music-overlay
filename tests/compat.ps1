# Run with Windows PowerShell after building both applications.
$ErrorActionPreference="Stop"
Add-Type -AssemblyName System.Drawing
$flags=[Reflection.BindingFlags]"NonPublic,Static"
function Assert-MediaCheck($result,$label){
 if(!$result){throw $label}
 Write-Output "PASS $label"
}
foreach($spotify in @($false,$true)){
 $folder=if($spotify){"spotify/"}else{""}
 $exe=if($spotify){"SpotifyOverlay"}else{"YouTubeMusicOverlay"}
 $file=Join-Path $PSScriptRoot "../$($folder)bin/$exe.exe"
 $type=[Reflection.Assembly]::LoadFile((Resolve-Path $file).Path).GetType("Mini")
 $fit=$type.GetMethod("FitPanel",$flags)
 foreach($percent in 100,125,150,175){
   foreach($area in [Drawing.Rectangle]::new(0,0,1366,728),[Drawing.Rectangle]::new(-1920,0,1920,1040)){
     $widget=[Drawing.Rectangle]::new($area.Right-198,$area.Bottom-48,198,48)
     $panel=$fit.Invoke($null,@($area,$widget,[int](480*$percent/100),[int](478*$percent/100)))
     Assert-MediaCheck ($area.Contains($panel)) "$exe panel bounds $percent% screen $($area.Width)"
   }
 }
 $hit=$type.GetMethod("RatingAt",$flags)
 Assert-MediaCheck ($hit.Invoke($null,@([Drawing.Point]::new(190,25),$spotify)) -eq $(if($spotify){1}else{-1})) "$exe heart or dislike"
 Assert-MediaCheck ($hit.Invoke($null,@([Drawing.Point]::new(164,25),$spotify)) -eq $(if($spotify){0}else{1})) "$exe like placement"
 foreach($pt in [Drawing.Point]::new(216,25),[Drawing.Point]::new(190,70),[Drawing.Point]::new(294,25)){
   Assert-MediaCheck ($hit.Invoke($null,@($pt,$spotify)) -eq 0) "$exe separate rating hit area"
 }
 $named=$type.GetMethod("Named",$flags)
 Assert-MediaCheck (!$named.Invoke($null,@("Like|Beğen","Dislike"))) "$exe no partial rating match"
 $track=$type.GetMethod("TrackStatus",$flags)
 Assert-MediaCheck ($track.Invoke($null,@($false,$true,$true,$false)) -eq "Oynatıcı çubuğundan") "$exe fallback"
 Assert-MediaCheck ($track.Invoke($null,@($false,$true,$false,$true)) -eq "Son bilgi beklemede") "$exe stale status"
 Assert-MediaCheck ($track.Invoke($null,@($true,$false,$false,$false)) -eq "Bilgi alınamadı") "$exe empty session"
 $report=$type.GetMethod("ReportText",$flags).Invoke($null,@("1.4.1",[string[]]@("Ses","Oturum"),[string[]]@("Var","Yok")))
 Assert-MediaCheck ($report -eq "1.4.1`r`nSes — Var`r`nOturum — Yok") "$exe report fields"
 $match=$type.GetMethod("MatchesApp",$flags)
 foreach($id in @("Chrome","msedge.exe","OtherPlayer","")){
  Assert-MediaCheck (!$match.Invoke($null,@($id,$spotify))) "$exe ignores [$id]"
 }
 foreach($id in @("Spotify.exe","SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify","C:\Apps\Spotify.exe","SpotifyPC.Desktop")){
  Assert-MediaCheck ($match.Invoke($null,@($id,$spotify)) -eq $spotify) "$exe Spotify identity $id"
 }
 foreach($id in @("Chrome.Profile 2._crx_cinhimbnkkaeohfgghhklpknlkffjgod","YouTube Music","YouTubeMusic")){
  Assert-MediaCheck ($match.Invoke($null,@($id,$spotify)) -ne $spotify) "$exe YouTube identity $id"
 }
 $rank=$type.GetMethod("Priority",$flags)
 Assert-MediaCheck ($rank.Invoke($null,@($true,$false)) -gt $rank.Invoke($null,@($false,$true))) "$exe active before paused"
 Assert-MediaCheck ($rank.Invoke($null,@($true,$true)) -gt $rank.Invoke($null,@($true,$false))) "$exe stable tie"
 $source=Get-Content (Join-Path $PSScriptRoot "../$($folder)src/Mini.cs") -Raw
 $skip=$source.Split(@("async void Skip(int direction)"),[StringSplitOptions]::None)[1].Split(@("protected override void OnMouseDown"),[StringSplitOptions]::None)[0]
 Assert-MediaCheck ($skip.Contains("TrySkipNextAsync") -and !$skip.Contains("OpenMusic(")) "$exe skip never explicitly launches"
 $b=New-Object Drawing.Bitmap 120,120
 foreach($fmt in @([Drawing.Imaging.ImageFormat]::Jpeg,[Drawing.Imaging.ImageFormat]::Png)){
  $stream=New-Object IO.MemoryStream
  $b.Save($stream,$fmt)
  $img=$type.GetMethod("DecodeCover",$flags).Invoke($null,(,$stream.ToArray()))
  Assert-MediaCheck ($img.Width -eq 96 -and $img.Height -eq 96) "$exe $fmt"
  $img.Dispose()
  $stream.Dispose()
 }
 $b.Dispose()
 $vh=$type.GetMethod("VolumeHit",$flags)
 Assert-MediaCheck (!$vh.Invoke($null,@([Drawing.Point]::new(233,55)))) "$exe speaker label cannot zero volume"
 Assert-MediaCheck (!$vh.Invoke($null,@([Drawing.Point]::new(226,76)))) "$exe volume gutter ignored"
 Assert-MediaCheck ($vh.Invoke($null,@([Drawing.Point]::new(233,76)))) "$exe intentional volume minimum"
 Assert-MediaCheck ($vh.Invoke($null,@([Drawing.Point]::new(300,76)))) "$exe intentional volume maximum"
 Assert-MediaCheck (!$source.Contains('SendKeys.SendWait(')) "$exe avoids racy SendKeys"
 Assert-MediaCheck ($source.Contains('SendCtrlKey(') -and $source.Contains('IsPlayerMuted(')) "$exe guards search against muting"
 Add-Type -AssemblyName System.Windows.Forms
 $allowHk=$type.GetMethod("IsAllowedHotkey",$flags)
 foreach($bad in @([Windows.Forms.Keys]::W,[Windows.Forms.Keys]::A,[Windows.Forms.Keys]::S,[Windows.Forms.Keys]::D,[Windows.Forms.Keys]::Space,[Windows.Forms.Keys]::Q,[Windows.Forms.Keys]::E,[Windows.Forms.Keys]::R,[Windows.Forms.Keys]::T,[Windows.Forms.Keys]::Tab,[Windows.Forms.Keys]::ShiftKey,[Windows.Forms.Keys]::D1,[Windows.Forms.Keys]::D2,[Windows.Forms.Keys]::D3,[Windows.Forms.Keys]::D4,[Windows.Forms.Keys]::D5,[Windows.Forms.Keys]::Return,[Windows.Forms.Keys]::Escape,[Windows.Forms.Keys]::LButton,[Windows.Forms.Keys]::RButton)){
   Assert-MediaCheck (!$allowHk.Invoke($null,@([uint32]0,$bad))) "$exe blocks bare $bad"
   Assert-MediaCheck (!$allowHk.Invoke($null,@([uint32]4,$bad))) "$exe blocks Shift+$bad"
 }
 foreach($ok in @(@([uint32]1,[Windows.Forms.Keys]::K),@([uint32]1,[Windows.Forms.Keys]::L),@([uint32]2,[Windows.Forms.Keys]::K),@([uint32]6,[Windows.Forms.Keys]::M),@([uint32]1,[Windows.Forms.Keys]::D1),@([uint32]0,[Windows.Forms.Keys]::NumPad1),@([uint32]0,[Windows.Forms.Keys]::NumPad5),@([uint32]0,[Windows.Forms.Keys]::F9),@([uint32]0,[Windows.Forms.Keys]::F13),@([uint32]0,[Windows.Forms.Keys]::F24),@([uint32]0,[Windows.Forms.Keys]::K),@([uint32]0,[Windows.Forms.Keys]::MButton),@([uint32]0,[Windows.Forms.Keys]::XButton1),@([uint32]0,[Windows.Forms.Keys]::XButton2),@([uint32]1,[Windows.Forms.Keys]::XButton1),@([uint32]2,[Windows.Forms.Keys]::XButton2),@([uint32]4,[Windows.Forms.Keys]::MButton))){
   Assert-MediaCheck ($allowHk.Invoke($null,@($ok[0],$ok[1]))) "$exe allows hotkey mods=$($ok[0]) key=$($ok[1])"
 }
 $isMouse=$type.GetMethod("IsMouseHotkey",$flags)
 Assert-MediaCheck ($isMouse.Invoke($null,@([uint32]4)) -and $isMouse.Invoke($null,@([uint32]5)) -and $isMouse.Invoke($null,@([uint32]6))) "$exe detects mouse hotkeys"
 Assert-MediaCheck (!$isMouse.Invoke($null,@([uint32]75)) -and !$isMouse.Invoke($null,@([uint32]1))) "$exe distinguishes non-mouse hotkeys"
 $hkText=$type.GetMethod("HotkeyText",$flags)
 Assert-MediaCheck ($hkText.Invoke($null,@([uint32]1,[uint32]75)) -eq "Alt + K") "$exe formats Alt + K"
 Assert-MediaCheck ($hkText.Invoke($null,@([uint32]0,[uint32]101)) -eq "Num 5") "$exe formats Num 5"
 Assert-MediaCheck ($hkText.Invoke($null,@([uint32]0,[uint32]4)) -eq "Mouse Orta") "$exe formats Mouse Orta"
 Assert-MediaCheck ($hkText.Invoke($null,@([uint32]0,[uint32]5)) -eq "Mouse 4") "$exe formats Mouse 4"
 Assert-MediaCheck ($hkText.Invoke($null,@([uint32]0,[uint32]6)) -eq "Mouse 5") "$exe formats Mouse 5"
 Assert-MediaCheck ($hkText.Invoke($null,@([uint32]1,[uint32]5)) -eq "Alt + Mouse 4") "$exe formats Alt + Mouse 4"
 $clamp=$type.GetMethod("ClampHome",$flags)
 foreach($area in [Drawing.Rectangle]::new(0,0,1920,1040),[Drawing.Rectangle]::new(-1920,0,1920,1040)){
   foreach($z in 75,100,130,150){
     $ew=[int][Math]::Round(316*$z/100.0); $eh=[int][Math]::Round(96*$z/100.0)
     foreach($corner in [Drawing.Point]::new($area.Left-20,$area.Top-20),[Drawing.Point]::new($area.Right-10,$area.Top),[Drawing.Point]::new($area.Left,$area.Bottom-10),[Drawing.Point]::new($area.Right-10,$area.Bottom-10)){
       $pos=$clamp.Invoke($null,@($area,$corner,$ew,$eh))
       $expandedRect=[Drawing.Rectangle]::new($pos.X,$pos.Y,$ew,$eh)
       Assert-MediaCheck ($area.Contains($expandedRect)) "$exe corner clamp $z% ($($corner.X),$($corner.Y))"
     }
   }
 }
 if(!$spotify){
  Assert-MediaCheck (!$source.Contains('"^0"')) "no zoom reset shortcut"
  $titleClass=$type.GetMethod("TitleClass",$flags)
  Assert-MediaCheck ($titleClass.Invoke($null,@("ytmusic-player-bar title extra"))) "reordered player classes"
  Assert-MediaCheck (!$titleClass.Invoke($null,@("subtitle style-scope ytmusic-player-bar"))) "ignore subtitle"
  Assert-MediaCheck (!$titleClass.Invoke($null,@("title style-scope playlist"))) "ignore playlist"
  Assert-MediaCheck ($titleClass.Invoke($null,@("title style-scope ytmusic-player-controls"))) "expanded player title"
  $button=$type.GetMethod("SkipButton",$flags)
  Assert-MediaCheck ($button.Invoke($null,@("","next-button style-scope ytmusic-player-controls","",1))) "expanded player next"
  $refresh=$type.GetMethod("NeedsRefresh",$flags)
  Assert-MediaCheck ($refresh.Invoke($null,@("CHROME","A","X","B","X"))) "missed track event"
  Assert-MediaCheck ($refresh.Invoke($null,@("CHROME","A","X","A","Y"))) "artist changed"
  Assert-MediaCheck (!$refresh.Invoke($null,@("CHROME","A","X","A","X"))) "skip unchanged"
  Assert-MediaCheck ($refresh.Invoke($null,@("PLAYER","A","X","A","X"))) "metadata restored"
  $button=$type.GetMethod("SkipButton",$flags)
  Assert-MediaCheck ($button.Invoke($null,@("","next-button style-scope ytmusic-player-bar","",1))) "language independent next"
  Assert-MediaCheck (!$button.Invoke($null,@("","carousel","Next",1))) "ignore carousel"
  Assert-MediaCheck ($button.Invoke($null,@("","ytmusic-player-bar","Anterior",-1))) "Spanish previous"
  Assert-MediaCheck ($type.GetMethod("IsPlayLabel",$flags).Invoke($null,@("Abspielen"))) "German play"
  $scope=$type.GetMethod("PlayerScope",$flags)
  $missing=$type.GetMethod("IsMissing",$flags)
  Assert-MediaCheck (!$missing.Invoke($null,@(2))) "retain metadata during transient failures"
  Assert-MediaCheck ($missing.Invoke($null,@(3))) "expire stale metadata"
  foreach($layout in "ytmusic-player-bar","ytmusic-player-controls"){
    Assert-MediaCheck ($scope.Invoke($null,@("play-pause-button style-scope $layout"))) "play without title in $layout"
    Assert-MediaCheck ($button.Invoke($null,@("","previous-button style-scope $layout","",-1))) "previous in $layout"
    Assert-MediaCheck ($button.Invoke($null,@("","$layout","Sonraki",1))) "localized next in $layout"
  }
  Assert-MediaCheck (!$scope.Invoke($null,@("play-pause-button style-scope ytmusic-playlist")))"ignore playlist controls"
  Assert-MediaCheck ($source.Contains('var label=resume?null:PlayerTitle(root);')) "play independent of title"
  Assert-MediaCheck (!$source.Split(@("static bool InvokePlayerSkip"),[StringSplitOptions]::None)[1].Split(@("async System.Threading.Tasks.Task SkipFromBar"),[StringSplitOptions]::None)[0].Contains("PlayerTitle(")) "skip independent of title"
  Assert-MediaCheck ($match.Invoke($null,@("Chrome._crx_cinhimbnkkghhklpknlkffjgod",$false))) "compact Chrome app id"
  $same=$type.GetMethod("SameTrack",$flags)
  Assert-MediaCheck (!$same.Invoke($null,@("Song","A","Song","B"))) "ignore different artist"
 }
}
