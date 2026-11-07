param([string]$OutputDirectory="$PSScriptRoot/_artifacts/realtime_spectrum_20261106/component")
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutputDirectory){throw 'Use a fresh spectrum test output directory'}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
$taskExe=Join-Path $OutputDirectory 'SpectrumTests.exe'
& 'C:/Program Files (x86)/Microsoft Visual Studio/2019/Community/MSBuild/Current/Bin/Roslyn/csc.exe' /nologo /optimize+ /warnaserror /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "/out:$taskExe" "$PSScriptRoot/Tests/NpSpectrumTests.cs" "$PSScriptRoot/USB512_interface/USB512_interface/NpSpectrumPanel.cs"
if($LASTEXITCODE){throw 'Spectrum fixture compilation failed'}
& $taskExe ([IO.Path]::GetFullPath($OutputDirectory)) | Tee-Object -FilePath (Join-Path $OutputDirectory 'result.txt')
if($LASTEXITCODE){throw 'Spectrum fixture failed'}
