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
$bar | Stop-Process -Force
$bar.WaitForExit()
$p = Start-Process "$PSScriptRoot\out\Toolbar.exe" -ArgumentList '--uninstall' -PassThru
if (!$p.WaitForExit(15000) -or $p.ExitCode -or (Test-Path $target) -or (Get-ItemProperty $key -Name $name -ErrorAction SilentlyContinue)) { throw 'Uninstall failed' }
Write-Host 'Passed verified download, install, startup registration, process launch and uninstall'
