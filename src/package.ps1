$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$target = Join-Path $root 'outputs'
New-Item -ItemType Directory -Force $target | Out-Null
$stage = New-Item -ItemType Directory (Join-Path $target ('portable-' + [Guid]::NewGuid().ToString('N')))
try {
    foreach ($file in @('OrbitDock.exe','Picker.exe','README.md')) {
        Copy-Item -LiteralPath (Join-Path $root $file) -Destination $stage.FullName
    }
    if (Test-Path (Join-Path $root 'Bridge.exe')) { Copy-Item -LiteralPath (Join-Path $root 'Bridge.exe') -Destination $stage.FullName }
    Copy-Item -LiteralPath (Join-Path $root 'docs') -Destination $stage.FullName -Recurse
    @('[OrbitDock]','Format=1','Preset=Starter') | Set-Content (Join-Path $stage.FullName 'Settings.ini') -Encoding Ascii
    Compress-Archive -Path (Join-Path $stage.FullName '*') -DestinationPath (Join-Path $target 'OrbitDock-Portable-x64.zip') -Force
} finally {
    if ($stage.Parent.FullName -eq $target -and $stage.Name -match '^portable-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
