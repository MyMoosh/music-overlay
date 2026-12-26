$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot\.."
try {
    $dll = Join-Path $env:TEMP ("Checks-" + [guid]::NewGuid() + ".dll")
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library "/out:$dll" src\MusicLaunch.cs installer\Setup.cs tests\Checks.cs
    if ($LASTEXITCODE) { throw 'Compile error' }
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
    $assembly.GetType('Checks').GetMethod('Run').Invoke($null,@())
} finally {
    if (Test-Path -LiteralPath $dll) { Remove-Item -LiteralPath $dll }
    Pop-Location
}

