$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$fx\WPF"
New-Item -ItemType Directory -Force out | Out-Null
& "$fx\csc.exe" /nologo /target:winexe /platform:x64 /out:out\Toolbar.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll "/r:$wpf\System.Speech.dll" "/r:$wpf\UIAutomationClient.dll" "/r:$wpf\UIAutomationTypes.dll" "/r:$wpf\WindowsBase.dll" "/resource:permissions\plugin.js,toolbar.plugin.js" Toolbar.cs Controls.cs Audio.cs TalkProbe.cs SharedState.cs Package.cs
if ($LASTEXITCODE) { throw 'Build failed' }
foreach ($arg in '--test','--smoke') {
    $p = Start-Process "$PSScriptRoot\out\Toolbar.exe" -ArgumentList $arg -PassThru
    if (!$p.WaitForExit(20000)) { $p.Kill(); throw "Timeout $arg" }
    if ($p.ExitCode) { throw "Failed $arg" }
    Write-Host "Passed $arg"
}
New-Item -ItemType Directory -Force out\desktop-plugins\toolbar-permissions | Out-Null
Copy-Item permissions\plugin.js out\desktop-plugins\toolbar-permissions\plugin.js
Get-FileHash out\desktop-plugins\toolbar-permissions\plugin.js
Copy-Item Package.md out\README.md
foreach ($verb in 'install','uninstall') {
    @"
@echo off
start "" /wait "%~dp0Toolbar.exe" --$verb
if errorlevel 1 (
 echo Setup failed. Check for an existing running companion or incompatible extension.
 pause
 exit /b 1
)
"@ | Set-Content -Encoding Ascii "out\$verb.cmd"
}
Copy-Item out\Toolbar.exe out\Install-Toolbar.exe
Get-FileHash out\Toolbar.exe
