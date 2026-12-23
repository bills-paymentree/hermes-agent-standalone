# Only for disposable GitHub-hosted runners.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true' -or $env:RUNNER_ENVIRONMENT -ne 'github-hosted') { throw 'Requires disposable GitHub-hosted runner' }
$target = "$env:LOCALAPPDATA\HermesAccessibilityToolbar\Toolbar.exe"
$key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$name = 'HermesAccessibilityToolbar'
if ((Test-Path $target) -or (Get-ItemProperty $key -Name $name -ErrorAction SilentlyContinue)) { throw 'Already installed' }
& "$PSScriptRoot\setup.ps1"
Start-Sleep -Seconds 2
if ((Get-ItemPropertyValue $key -Name $name) -ne ('"' + $target + '"')) { throw 'Incorrect startup entry' }
$bar = Get-Process -Name Toolbar | Where-Object Path -eq $target
if (!$bar) { throw 'Toolbar not running' }
$plugin="$env:LOCALAPPDATA\hermes\desktop-plugins\toolbar-permissions\plugin.js"
if((Get-FileHash $plugin).Hash -ne (Get-FileHash "$PSScriptRoot\permissions\plugin.js").Hash){throw 'Installed extension mismatch'}
$state=Get-Content -Raw "$env:LOCALAPPDATA\HermesAccessibilityToolbar\audio-state.json" |ConvertFrom-Json
if($state.schema -ne 1 -or $state.state -ne 'unknown' -or $bar.MainWindowHandle -ne [intptr]::Zero){throw 'Expected silent fail-closed listener'}
$bar | Stop-Process -Force
$bar.WaitForExit()
$p = Start-Process "$PSScriptRoot\out\Toolbar.exe" -ArgumentList '--uninstall' -PassThru
if (!$p.WaitForExit(15000) -or $p.ExitCode -or (Test-Path $target) -or (Get-ItemProperty $key -Name $name -ErrorAction SilentlyContinue)) { throw 'Uninstall failed' }
if(Test-Path $plugin){throw 'Extension not removed'}
Write-Host 'Passed integrated install, shared state, hidden toolbar, startup and uninstall'

function Start-AudioLease([string]$kind) {
    $si = New-Object System.Diagnostics.ProcessStartInfo
    $si.FileName = "$PSScriptRoot\out\Toolbar.exe"
    $si.Arguments = "--lease $kind"
    $si.UseShellExecute = $false
    $si.RedirectStandardInput = $true
    $si.RedirectStandardOutput = $true
    [Diagnostics.Process]::Start($si)
}
function Assert-Line($task,$expected) {
    if (!$task.Wait(5000) -or $task.Result -ne $expected) { throw "Missing $expected" }
}
$mic = Start-AudioLease mic
Assert-Line $mic.StandardOutput.ReadLineAsync() 'ready'
$speech = Start-AudioLease speech
$ready = $speech.StandardOutput.ReadLineAsync()
if ($ready.Wait(500)) { throw 'Speech interrupted mic' }
$mic.StandardInput.Close()
Assert-Line $ready 'ready'
$stop = [Threading.EventWaitHandle]::OpenExisting('Local\HermesToolbar.Stop.v1')
$stop.Set() | Out-Null
$stop.Dispose()
Assert-Line $speech.StandardOutput.ReadLineAsync() 'stop'
$next = Start-AudioLease mic
$nextReady = $next.StandardOutput.ReadLineAsync()
if ($nextReady.Wait(500)) { throw 'Released before speech stop acknowledged' }
$speech.StandardInput.Close()
Assert-Line $nextReady 'ready'
$next.StandardInput.Close()
if (!$next.WaitForExit(5000)) { throw 'Mic did not finish' }
Write-Host 'Passed microphone exclusion, speaker stop and release'
