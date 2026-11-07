param([Parameter(Mandatory=$true)][string]$ConsoleExecutable,[string]$OutputDirectory="$PSScriptRoot/_artifacts/gui-review-checks")
$ErrorActionPreference='Stop'
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
$taskCompiler='C:/Program Files (x86)/Microsoft Visual Studio/2019/Community/MSBuild/Current/Bin/Roslyn/csc.exe'
foreach($taskName in 'NpGuiReviewTests','NpBleWorkflowTests'){
    $taskExe=Join-Path $OutputDirectory ($taskName+'.exe')
    & $taskCompiler /nologo /warnaserror /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll "/out:$taskExe" "$PSScriptRoot/Tests/$taskName.cs"
    if($LASTEXITCODE){throw "$taskName compilation failed"}
    & $taskExe ([IO.Path]::GetFullPath($ConsoleExecutable)) (Join-Path ([IO.Path]::GetFullPath($OutputDirectory)) 'ble-recordings.png')
    if($LASTEXITCODE){throw "$taskName failed"}
}
& "$PSScriptRoot/test_firmware_shared.ps1" -ConsoleExecutable $ConsoleExecutable -OutputDirectory (Join-Path $OutputDirectory 'firmware')
if($LASTEXITCODE){throw 'Shared firmware checks failed'}
& "$PSScriptRoot/test_probe_info_layout.ps1" -ConsoleExecutable $ConsoleExecutable -OutputDirectory (Join-Path $OutputDirectory 'layout')
if($LASTEXITCODE){throw 'Probe metadata/layout checks failed'}
