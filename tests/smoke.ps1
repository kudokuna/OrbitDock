$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$exe = Join-Path $root 'OrbitDock.exe'
if (!(Test-Path $exe) -or !(Test-Path (Join-Path $root 'Picker.exe'))) { throw 'Build both executables first.' }
$testDir = Join-Path ([IO.Path]::GetTempPath()) ('OrbitDock-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testDir | Out-Null
Write-Output "Test directory $testDir"
foreach ($mode in @('select','cancel','starter')) {
    $dir = New-Item -Path (Join-Path $testDir $mode) -ItemType Directory
    $profile = Join-Path $dir.FullName 'dock.xml'
    if ($mode -ne 'starter') { '<Settings><Items/><Size>36</Size></Settings>' | Set-Content $profile -Encoding UTF8 }
    $options = '/test'
    if ($mode -ne 'select') { $options += ' /cancel' }
    if ($mode -eq 'starter') { $options += ' /clean' }
    $dock = Start-Process -FilePath $exe -WorkingDirectory $dir.FullName -ArgumentList $options -PassThru
    if ($mode -ne 'select') {
        $until = (Get-Date).AddSeconds(12)
        do {
            Start-Sleep -Milliseconds 200
            $child = Get-CimInstance Win32_Process -Filter "ParentProcessId = $($dock.Id) AND Name = 'Picker.exe'" | Select-Object -First 1
            if ($child) {
                $picker = Get-Process -Id $child.ProcessId -ErrorAction SilentlyContinue
                if ($picker -and $picker.MainWindowHandle -ne 0) { [void]$picker.CloseMainWindow(); break }
            }
        } while ((Get-Date) -lt $until -and !$dock.HasExited)
    }
    if (!$dock.WaitForExit(22000)) { throw "Dock timed out in $mode" }
    $report = Get-Content "$profile.report" -Raw
    Write-Output $report
    if ($report -notmatch '64bit=True' -or $report -notmatch 'UI ticks=([1-9]\d*)') { throw 'No UI heartbeat.' }
    if ($mode -eq 'select' -and $report -notmatch 'saved=1, app=Microsoft.WindowsCalculator_.+!,?.*icon=True') { throw 'Calculator was not saved.' }
    if ($mode -eq 'cancel' -and $report -notmatch 'saved=0,') { throw 'Cancel changed the layout.' }
    if ($mode -eq 'starter') {
        [xml]$state = Get-Content $profile -Raw -Encoding UTF8
        $items = $state.Settings.Items.Item
        if ($items.Count -ne 5 -or $items[3].Target -ne 'ms-settings:' -or $items[4].Special -ne 'bin') {
            throw 'Unexpected starter profile.'
        }
    }
}
