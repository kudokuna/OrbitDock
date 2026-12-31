$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
$dir=New-Item -ItemType Directory (Join-Path ([IO.Path]::GetTempPath()) ('OrbitDesktop-'+[guid]::NewGuid().ToString('N')))
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$files=Get-ChildItem (Join-Path $root 'src') -Filter '*.cs' | Where-Object Name -ne 'Picker.cs' | Select-Object -ExpandProperty FullName
New-Item -ItemType Directory -Force (Join-Path $dir.FullName 'docs') | Out-Null
Copy-Item (Join-Path $root 'docs\languages') (Join-Path $dir.FullName 'docs') -Recurse
Push-Location $dir.FullName
try {
    Write-Output "Desktop test files $($dir.FullName)"
    & "$f\csc.exe" /nologo /platform:x64 /target:exe /main:Dock.DesktopCheck /out:check.exe "/lib:$f\WPF" /r:PresentationFramework.dll,PresentationCore.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll,Microsoft.VisualBasic.dll @files "$PSScriptRoot\Desktop.cs"
    if($LASTEXITCODE){throw 'Build failed'}
    & .\check.exe
    if($LASTEXITCODE){throw 'Desktop test failed'}
} finally { Pop-Location }
