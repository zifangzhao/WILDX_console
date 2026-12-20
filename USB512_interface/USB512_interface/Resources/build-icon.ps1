param([string]$OutputDirectory = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
& node (Join-Path $PSScriptRoot 'build-icon.cjs') ([IO.Path]::GetFullPath($OutputDirectory))
if ($LASTEXITCODE) { throw 'Icon generation failed. Check that Node.js and sharp are available.' }
