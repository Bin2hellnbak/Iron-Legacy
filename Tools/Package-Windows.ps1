#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9._-]{1,64}$')][string]$BuildId,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-f]{40}$')][string]$Commit,
    [string]$Player = 'Game/Builds/Windows',
    [string]$Output = 'artifacts'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
if (!$IsWindows) { throw 'The packaged player must be tested on Windows.' }
$source = (Resolve-Path -LiteralPath $Player).Path
$destination = [IO.Path]::GetFullPath($Output)
if ($destination.StartsWith($source, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Put the output folder outside the player.'
}
$check = Join-Path ([IO.Path]::GetTempPath()) ('Iron Legacy Check ' + [guid]::NewGuid().ToString('N'))
$staging = Join-Path $check 'staging'
$unpacked = Join-Path $check 'unpacked'
$archiveName = "IronLegacy-Win64-$BuildId.zip"
$zip = Join-Path $check $archiveName
$final = Join-Path $destination $archiveName
if (Test-Path -LiteralPath $final) { throw "A package already exists for $BuildId. Use a new build ID." }

function Test-PlayerLayout([string]$Root) {
    foreach ($relative in @('IronLegacy.exe','UnityPlayer.dll','IronLegacy_Data/globalgamemanagers',
        'IronLegacy_Data/Managed/Assembly-CSharp.dll','IronLegacy_Data/level0',
        'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll')) {
        $item = Join-Path $Root $relative
        if (!(Test-Path -LiteralPath $item -PathType Leaf) -or (Get-Item -LiteralPath $item).Length -eq 0) {
            throw "Missing or empty player file $relative"
        }
    }
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead((Join-Path $Root 'IronLegacy.exe')))
    try {
        if ($reader.ReadUInt16() -ne 0x5A4D) { throw 'Invalid EXE signature' }
        $reader.BaseStream.Position = 60
        $reader.BaseStream.Position = $reader.ReadUInt32()
        if ($reader.ReadUInt32() -ne 0x4550 -or $reader.ReadUInt16() -ne 0x8664) {
            throw 'Expected a native x64 Windows executable.'
        }
    } finally { $reader.Dispose() }
}

Test-PlayerLayout $source
New-Item -ItemType Directory -Path $staging | Out-Null
foreach ($part in Get-ChildItem -LiteralPath $source -Force) {
    if ($part.Name -match 'DoNotShip|BackUpThisFolder|\.pdb$|\.provenance\.json$') { continue }
    Copy-Item -LiteralPath $part.FullName -Destination $staging -Recurse
}
& "$PSScriptRoot/Build-Voice.ps1" -Output $staging
$unexpected = Get-ChildItem -LiteralPath $staging -Recurse -File -Force |
    Where-Object { $_.Name -match '(^\.env|\.ulf$|\.alf$|\.key$|\.pem$|\.pfx$|\.p12$|\.pdb$)' }
if ($unexpected) { throw 'Found a credential or debug file in the Windows player.' }
$sourceTime = git show -s --format=%ct $Commit
if ($LASTEXITCODE -or $sourceTime -notmatch '^[0-9]+$') { throw 'Cannot read source timestamp' }
@($BuildId, "Commit $Commit", "SourceTime $sourceTime", 'Windows 10/11 x64', 'Start IronLegacy.exe. Keep the extracted folder together.') |
    Set-Content -LiteralPath (Join-Path $staging 'VERSION.txt') -Encoding utf8NoBOM
[IO.Compression.ZipFile]::CreateFromDirectory($staging, $zip, [IO.Compression.CompressionLevel]::Optimal, $false)
[IO.Compression.ZipFile]::ExtractToDirectory($zip, $unpacked)
Test-PlayerLayout $unpacked

foreach ($mode in 'harbor','trial') {
    $log = Join-Path $check "$mode.log"
    $options = @('-batchmode','-nographics','-tmSmoke','-logFile',('"' + $log + '"'))
    if ($mode -eq 'trial') { $options += '-tmTrial' }
    $process = Start-Process -FilePath (Join-Path $unpacked 'IronLegacy.exe') -WorkingDirectory $unpacked -WindowStyle Hidden -PassThru -ArgumentList $options
    if (!$process.WaitForExit(90000)) {
        $process.Kill()
        throw "Startup check timed out. Inspect $log"
    }
    $lines = Get-Content -LiteralPath $log
    if ($process.ExitCode -ne 0 -or $lines -notcontains "TM_SMOKE_PASS $BuildId" -or
        ($lines -match '(Exception:|Assertion failed|NullReferenceException|MissingMethodException)')) {
        $lines | Select-Object -Last 55
        throw "$mode check failed with exit code $($process.ExitCode). Inspect $log"
    }
}
[IO.Directory]::CreateDirectory($destination) | Out-Null
[IO.File]::Copy($zip, $final, $false)
$hash = (Get-FileHash -LiteralPath $final -Algorithm SHA256).Hash
Write-Output "PASS $BuildId | x64, layout, 3D player, simulated keyboard and controller, ramp, collision, legacy trial and saves"
Write-Output "$final   SHA256 $hash"
if ($env:GITHUB_STEP_SUMMARY) {
    @("Windows x64 automated checks passed for $BuildId.", '', "SHA256 $hash", '', 'Human playtesting remains separate.') |
        Add-Content -LiteralPath $env:GITHUB_STEP_SUMMARY
}
# Only remove the unique scratch directory created above, after a successful check.
$resolved = (Resolve-Path -LiteralPath $check).Path
if ([IO.Path]::GetDirectoryName($resolved) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -and
    [IO.Path]::GetFileName($resolved) -match '^Iron Legacy Check [a-f0-9]{32}$' -and $resolved -eq $check) {
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
