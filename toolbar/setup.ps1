# Run from the toolbar directory with authenticated GitHub CLI on Windows x64.
$ErrorActionPreference = 'Stop'
$repo = 'bills-paymentree/hermes-agent-standalone'
$run = '50904137786'
$artifact = 'Hermes-Accessibility-Toolbar-1.00-preview-Windows-x64'
$expected = 'C8E010865470EB77FF163E7F288A7237AB1E68ACE1DCCF7077E748863ADF5997'
$work = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
New-Item -ItemType Directory -Path $work | Out-Null
try {
    gh run download $run --repo $repo --name $artifact --dir $work
    if ($LASTEXITCODE) { throw 'Download failed. Check GitHub access and artifact expiry.' }
    $exe = Join-Path $work Toolbar.exe
    if ((Get-FileHash -Algorithm SHA256 $exe).Hash -ne $expected) { throw 'Unexpected executable hash. Installation cancelled.' }
    $proc = Start-Process $exe -ArgumentList '--install' -PassThru
    if (!$proc.WaitForExit(15000)) { throw 'Setup did not finish.' }
    if ($proc.ExitCode) { throw 'Installation failed. Exit any running toolbar before retrying.' }
    Write-Host 'Toolbar installed. Open a Hermes chat.'
} finally {
    Remove-Item -LiteralPath $work -Recurse -Force
}
