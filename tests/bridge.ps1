param([string]$Zig="zig",[string]$ClockRoot="")
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$dir=New-Item -Type Directory (Join-Path ([IO.Path]::GetTempPath()) ("OrbitBridge-"+[guid]::NewGuid().ToString("N")))
$folder=New-Item -Type Directory -Force (Join-Path $dir.FullName 'Docklets\Probe')
Copy-Item (Join-Path $root 'Bridge.exe') $dir.FullName
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$files=Get-ChildItem (Join-Path $root 'src') -Filter '*.cs'|Where-Object Name -ne 'Picker.cs'|Select-Object -ExpandProperty FullName
Push-Location $dir.FullName
try{
 & $Zig c++ -target x86-windows-gnu -Os -shared -nostdlib++ -fno-exceptions -fno-rtti "$PSScriptRoot\Probe.cpp" "$PSScriptRoot\Probe.def" -o "$($folder.FullName)\Probe.dll" -lshell32 -luser32
 if($LASTEXITCODE){throw 'Probe build failed'}
 & "$f\csc.exe" /nologo /platform:x64 /target:exe /main:Dock.BridgeCheck /out:check.exe "/lib:$f\WPF" /r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll,Microsoft.VisualBasic.dll @files "$PSScriptRoot\BridgeCheck.cs"
 if($LASTEXITCODE){throw 'Bridge test build failed'}
 if($ClockRoot){ & .\check.exe $ClockRoot }else{ & .\check.exe }
 if($LASTEXITCODE){throw 'Bridge test failed'}
}finally{Pop-Location}
