$ErrorActionPreference = 'Stop'
$proc = Start-Process "$PSScriptRoot\out\Install-Toolbar.exe" -PassThru
if (!$proc.WaitForExit(15000) -or $proc.ExitCode) { throw 'Install failed. Exit the running toolbar and retry.' }
