param([string]$Zig="zig")
Set-Location (Split-Path $PSScriptRoot)
& $Zig c++ -target x86-windows-gnu -Os -std=c++14 -fno-exceptions -fno-rtti -nostdlib++ src\Bridge.cpp src\Bridge.def -o Bridge.exe -luser32 -lgdiplus -lcomdlg32 '-Wl,--subsystem,windows'
if($LASTEXITCODE){throw "Bridge build failed"}
