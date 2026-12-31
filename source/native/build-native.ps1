param([string]$LlvmBin)
$ErrorActionPreference='Stop'
$clang=if($LlvmBin){Join-Path $LlvmBin 'clang.exe'}else{(Get-Command clang.exe).Source}
$link=if($LlvmBin){Join-Path $LlvmBin 'lld-link.exe'}else{(Get-Command lld-link.exe).Source}
$out=Join-Path $PSScriptRoot '..\build\native'
[void](New-Item -ItemType Directory -Force -Path $out)
Push-Location $out
try{
 & $clang --target=i686-pc-windows-msvc -O2 -ffreestanding -fno-stack-protector -c "$PSScriptRoot\timer.c" -o timer.obj
 if($LASTEXITCODE){throw 'Clang failed'}
 & $link /lib "/def:$PSScriptRoot\kernel.def" /machine:x86 /out:kernel.lib
 if($LASTEXITCODE){throw 'Import library failed'}
 $aliases=@('GetTickCount@0','OpenFileMappingA@12','MapViewOfFile@20','CloseHandle@4','GetCurrentProcessId@0','UnmapViewOfFile@4') | ForEach-Object {"/alternatename:__imp__$_=__imp__"+($_.Split('@')[0])}
 & $link /dll /noentry /machine:x86 /nodefaultlib /safeseh:no /export:vkNegotiateLoaderLayerInterfaceVersion=_vkNegotiateLoaderLayerInterfaceVersion@4 /out:SpawnHUD.dll @aliases timer.obj kernel.lib
 if($LASTEXITCODE){throw 'Vulkan layer link failed'}
}finally{Pop-Location}
