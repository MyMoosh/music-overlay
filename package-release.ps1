$ErrorActionPreference='Stop'
& "$PSScriptRoot/tests/compat.ps1"
$key=[Security.Cryptography.CngKey]::Open('MyMoosh.MusicOverlay.Release.1')
$rsa=[Security.Cryptography.RSACng]::new($key)
try {
 if(!(Get-Content "$PSScriptRoot/src/Updates.cs" -Raw).Contains($rsa.ToXmlString($false))){throw 'Unexpected signing key'}
 $dest=Join-Path $PSScriptRoot 'bin/release'
 New-Item -ItemType Directory -Force $dest | Out-Null
 $lastVersion=$null
 $sums=foreach($app in 'YouTubeMusicOverlay','SpotifyOverlay'){
    $folder=if($app -eq 'SpotifyOverlay'){"$PSScriptRoot/spotify/bin"}else{"$PSScriptRoot/bin"}
    $exe="$folder/$app.exe"
    $setup="$folder/$app-Setup.exe"
    $version=[Reflection.AssemblyName]::GetAssemblyName($exe).Version
    if($lastVersion -and $version -ne $lastVersion){throw 'Version mismatch'}
    $lastVersion=$version
    $hash=(Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash
    $bundle=[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($setup))
    $resource='Mini'
    $stream=$bundle.GetManifestResourceStream($resource)
    try{if((Get-FileHash -InputStream $stream).Hash -ne $hash){throw 'Installer mismatch'}}finally{$stream.Dispose()}
    $payload="$app|$version|$hash"
    $signature=$rsa.SignData([Text.Encoding]::ASCII.GetBytes($payload),[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
    [IO.File]::WriteAllText("$dest/$app.update","$payload|$([Convert]::ToBase64String($signature))",[Text.Encoding]::ASCII)
    Copy-Item -LiteralPath $exe,$setup -Destination $dest -Force
    foreach($file in "$app.exe","$app-Setup.exe","$app.update"){
      "$((Get-FileHash -LiteralPath "$dest/$file").Hash.ToLowerInvariant())  $file"
    }
 }
 $sums | Set-Content "$dest/SHA256SUMS.txt" -Encoding ascii
 & "$PSScriptRoot/tests/updates.ps1"
 Write-Output "Signed release $lastVersion in $dest"
} finally {$rsa.Dispose();$key.Dispose()}
