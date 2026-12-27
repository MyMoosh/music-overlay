$ErrorActionPreference='Stop'
$dir=Join-Path $PSScriptRoot ("..\bin\flow-"+[guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory $dir | Out-Null
$dir=(Resolve-Path $dir).Path
$key=[Security.Cryptography.RSA]::Create(2048)
try {
 $code=Get-Content "$PSScriptRoot\..\src\Updates.cs" -Raw
 $code=$code -replace '<RSAKeyValue>.*?</RSAKeyValue>',$key.ToXmlString($false)
 $code=$code -replace 'static readonly string InstallDir=.*?;', 'static readonly string InstallDir=AppDomain.CurrentDomain.BaseDirectory;'
 $code=$code.Substring(0,$code.IndexOf(' static bool GameInFront()'))+'
 const string ApplicationName="TestUpdate";
 static bool GameInFront(){return File.Exists(Path.Combine(InstallDir,"game"));}
 static void LogMedia(string stage,Exception ex){File.AppendAllText(Path.Combine(InstallDir,"log"),stage+" "+ex.Message);}
 static void Main(string[] args){
 if(args.Length>0&&args[0]=="--apply-update"){ApplyUpdate(args);return;}
 if(args.Length==0&&StartUpdate(false))return;
 if(args.Length>0&&args[0]=="--updated"&&File.Exists(Path.Combine(InstallDir,"fail")))return;
 UpdateReady(args);
 File.WriteAllText(Path.Combine(InstallDir,"result"),Current.ToString());
 }
 '+$code.Substring($code.IndexOf(' static Process LaunchUpdate('))
 foreach($v in '1.0.0.0','2.0.0.0'){
   ($code -replace 'AssemblyVersion\("[0-9.]+"\)', ("AssemblyVersion(`""+$v+"`")")) | Set-Content "$dir\fixture.cs" -Encoding utf8BOM
   & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe "/out:$dir\$v.exe" "$dir\fixture.cs"
   if($LASTEXITCODE){throw 'fixture compile'}
 }
 foreach($mode in 'game','fail','success'){
   $case=New-Item -ItemType Directory "$dir\$mode"
   Copy-Item "$dir\1.0.0.0.exe" "$case\TestUpdate.exe"
   Copy-Item "$dir\2.0.0.0.exe" "$case\pending.exe"
   $payload="TestUpdate|2.0.0.0|$((Get-FileHash "$case\pending.exe").Hash)"
   $signature=$key.SignData([Text.Encoding]::ASCII.GetBytes($payload),[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
   "$payload|$([Convert]::ToBase64String($signature))" | Set-Content "$case\pending.update" -Encoding ascii
   Set-Content "$case\$mode" 'test'
   & "$case\TestUpdate.exe"
   for($i=0;$i -lt 120 -and !(Test-Path "$case\result");$i++){Start-Sleep -Milliseconds 100}
   $expected=if($mode -eq 'success'){'2.0.0.0'}else{'1.0.0.0'}
   if((Get-Content "$case\result" -Raw) -ne $expected -or (Get-FileHash "$case\TestUpdate.exe").Hash -ne (Get-FileHash "$dir\$expected.exe").Hash){throw $mode}
   if($mode -eq 'fail' -and !(Test-Path "$case\log")){throw 'rollback not attempted'}
   "PASS update flow $mode"
 }
}finally{$key.Dispose()}
