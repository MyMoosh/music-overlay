$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot\.."
try {
    $dll = Join-Path $env:TEMP ("Checks-" + [guid]::NewGuid() + ".dll")
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:library "/out:$dll" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationClient.dll" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\UIAutomationTypes.dll" "/r:$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" installer\ChromeInstall.cs src\MusicLaunch.cs installer\Cleanup.cs installer\Setup.cs tests\Checks.cs
    if ($LASTEXITCODE) { throw 'Compile error' }
    $assembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll))
    $assembly.GetType('Checks').GetMethod('Run').Invoke($null,@())
} finally {
    if (Test-Path -LiteralPath $dll) { Remove-Item -LiteralPath $dll }
    Pop-Location
}
