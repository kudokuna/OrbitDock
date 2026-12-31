$ErrorActionPreference="Stop"
Set-Location (Split-Path $PSScriptRoot)
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$f\csc.exe" /nologo /platform:x64 /target:winexe /out:Picker.exe /win32icon:src\Orbit.ico src\Picker.cs src\Locale.cs
if($LASTEXITCODE){throw "Picker failed"}
& "$f\csc.exe" /nologo /platform:x64 /target:winexe /out:OrbitDock.exe /win32icon:src\Orbit.ico "/lib:$f\WPF" /r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll src\Orbit.cs src\Effects.cs src\Style.cs src\Gallery.cs src\Locale.cs src\Windows.cs src\Shortcuts.cs src\Minimized.cs src\Captions.cs src\Docklets.cs src\Starter.cs src\Drop.cs src\Migration.cs src\Portable.cs /r:Microsoft.VisualBasic.dll
if($LASTEXITCODE){throw "Dock failed"}
