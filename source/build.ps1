[CmdletBinding()]
param([switch]$Test,[switch]$Native,[string]$LlvmBin)
$ErrorActionPreference='Stop'
if($LlvmBin){$LlvmBin=(Resolve-Path -LiteralPath $LlvmBin).Path}
Push-Location $PSScriptRoot
try{
 $csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
 if(!(Test-Path $csc)){$csc="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"}
 if(!(Test-Path $csc)){throw 'Install .NET Framework 4.8.'}
 $out=Join-Path $PSScriptRoot 'build\release'
 [void](New-Item -ItemType Directory -Force -Path $out)
 $lib='assets\SpawnHUD.dll'
 if($Native){
  & .\native\build-native.ps1 -LlvmBin $LlvmBin
  $lib='build\native\SpawnHUD.dll'
 }
 $resources=@("/resource:$lib,SpawnHUD.dll")
 foreach($file in 'SpawnHUD.json','SpawnMaps.txt','PopArt.png'){
  $resources+="/resource:assets\$file,$file"
 }
 $src=@('src\TeamChat.cs','src\Portable.cs','src\reader.cs','src\meta.cs','src\dx.cs','src\digits.cs')
 if($Native){
  $custom="$out\LocalPortable.cs"
  $suffix=(Get-FileHash $lib).Hash.Substring(0,12)
  (Get-Content 'src\Portable.cs' -Raw).Replace('v1.0.5-1',"local-$suffix") | Set-Content -LiteralPath $custom -Encoding utf8
  $src=@($src | Where-Object {$_ -ne 'src\Portable.cs'}) + $custom
 }
  $src+='src\SpawnEstimate.cs','src\RtssLaunch.cs','src\Riva.cs','src\GameLaunch.cs','src\SpawnTimer.cs','src\Brand.cs'
 $exe="$out\WolfOSP-SpawnTimer.exe"
 & $csc /nologo /target:winexe /unsafe /optimize+ /platform:anycpu /win32icon:assets\Wolf.ico "/out:$exe" @resources @src
 if($LASTEXITCODE){throw 'Launcher build failed'}
 Write-Output $exe
 if($Test){
  $p=Start-Process -FilePath $exe -WorkingDirectory $out -WindowStyle Hidden -ArgumentList '--test' -PassThru -Wait
  if($p.ExitCode){throw "Self-test failed $($p.ExitCode)"}
  & $csc /nologo /target:exe /main:VerifyMaps /unsafe /optimize+ /platform:anycpu "/out:$out\VerifyMaps.exe" @resources @src tests\VerifyMaps.cs tests\RegressionTest.cs
  if($LASTEXITCODE){throw 'Test build failed'}
  Push-Location tests
  try{& "$out\VerifyMaps.exe";if($LASTEXITCODE){throw "Map tests failed $LASTEXITCODE"}}finally{Pop-Location}
 }
}finally{Pop-Location}
