$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
$metadata = Join-Path $env:WINDIR 'System32\WinMetadata'
$dest = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Force -Path $dest | Out-Null
$refs = foreach ($name in @('System.Runtime','System.Runtime.WindowsRuntime','System.Runtime.InteropServices.WindowsRuntime','System.Runtime.Extensions','System.Collections','System.Threading.Tasks','System.IO')) {
    $file = Join-Path $framework "$name.dll"
    if (Test-Path -LiteralPath $file) { "/r:$file" }
}
foreach ($name in @('Windows.Media','Windows.Foundation','Windows.Storage')) {
    $file = Join-Path $metadata "$name.winmd"
    if (!(Test-Path -LiteralPath $file)) { throw "Missing $file" }
    $refs += "/r:$file"
}
$out = Join-Path $dest 'SpotifyOverlay.exe'
$refs += @("/r:$framework\WPF\PresentationCore.dll","/r:$framework\WPF\UIAutomationClient.dll","/r:$framework\WPF\UIAutomationTypes.dll","/r:$framework\WPF\WindowsBase.dll")
& $csc /nologo /target:winexe /r:System.Xaml.dll /optimize+ "/win32icon:$PSScriptRoot\assets\SpotifyOverlay.ico" "/out:$out" $refs (Join-Path $PSScriptRoot '..\src\MediaCompat.cs') (Join-Path $PSScriptRoot '..\src\Diagnostics.cs') (Join-Path $PSScriptRoot '..\src\Ratings.cs') (Join-Path $PSScriptRoot '..\src\Hotkey.cs') (Join-Path $PSScriptRoot '..\src\Updates.cs') (Join-Path $PSScriptRoot 'src\Mini.cs') (Join-Path $PSScriptRoot 'src\Volume.cs') (Join-Path $PSScriptRoot 'src\MusicLaunch.cs')
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
Get-Item -LiteralPath $out | Select-Object FullName,Length
$digestFile = Join-Path $dest 'Mini.sha256'
Set-Content -LiteralPath $digestFile -Value (Get-FileHash -LiteralPath $out -Algorithm SHA256).Hash -Encoding ascii
$installer = Join-Path $dest 'SpotifyOverlay-Setup.exe'
& $csc /nologo /target:winexe /r:System.Xaml.dll /optimize+ "/win32icon:$PSScriptRoot\assets\SpotifyOverlay.ico" "/resource:$out,Mini" "/resource:$PSScriptRoot\assets\SpotifyOverlay.ico,WidgetIcon" "/resource:$digestFile,Mini.sha256" "/out:$installer" $refs (Join-Path $PSScriptRoot '..\installer\Cleanup.cs') (Join-Path $PSScriptRoot 'installer\Setup.cs') (Join-Path $PSScriptRoot 'src\MusicLaunch.cs')
if ($LASTEXITCODE -ne 0) { throw 'Installer build failed' }
$bundle = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($installer))
$stream = $bundle.GetManifestResourceStream('Mini')
try {
    if ((Get-FileHash -InputStream $stream).Hash -ne (Get-FileHash -LiteralPath $out).Hash) { throw 'Embedded application mismatch' }
} finally { $stream.Dispose() }
$hash = (Get-FileHash -LiteralPath $installer).Hash.ToLowerInvariant()
Set-Content (Join-Path $dest 'SHA256SUMS.txt') "$hash  SpotifyOverlay-Setup.exe" -Encoding ascii
Get-Item -LiteralPath $installer | Select-Object FullName,Length
