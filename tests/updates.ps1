$ErrorActionPreference='Stop'
$out=Join-Path $PSScriptRoot '..\bin\UpdateChecks.exe'
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo "/out:$out" "$PSScriptRoot\UpdateChecks.cs"
if($LASTEXITCODE){throw 'Update test compile failed'}
& $out "$PSScriptRoot\..\bin\release"
if($LASTEXITCODE){throw 'Update test failed'}
