#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$FullZip,
    [Parameter(Mandatory)][string]$ReleaseDir,
    [string]$PreviousZip
)
$ErrorActionPreference='Stop'
$work=Join-Path ([IO.Path]::GetTempPath()) ('IronLegacyUpdateCheck-' + [guid]::NewGuid().ToString('N'))
$old=Join-Path $work 'old'
$full=Join-Path $work 'full'
$patched=Join-Path $work 'patched'
$info=Get-Content -Raw -LiteralPath (Join-Path $ReleaseDir 'iron-legacy.json') | ConvertFrom-Json
$inventory=Join-Path $ReleaseDir 'iron-legacy-inventory.json'
if ((Get-FileHash -LiteralPath $inventory).Hash -ne $info.inventoryHash) {throw 'Invalid inventory digest'}
Add-Type -Path (Join-Path $PSScriptRoot '../Game/Assets/Trial/WindowsUpdate.cs')
$data=Get-Content -LiteralPath $inventory -Raw | ConvertFrom-Json -AsHashtable
$files=[Titanium.Trial.ReleaseFiles]::new()
$files.build=$data.build
$files.sourceTime=$data.sourceTime
$files.entries=@($data.entries | ForEach-Object { [Titanium.Trial.ReleaseFiles+Entry]@{path=$_.path;hash=$_.hash} })
$zip=(Resolve-Path -LiteralPath $FullZip).Path
[IO.Directory]::CreateDirectory($work) | Out-Null
[Titanium.Trial.WindowsUpdate]::Stage($old,$full,$files,$zip,$info.fullHash,$false)
Write-Output "PASS standalone and all $($files.entries.Count) installed hashes"
$bad=Join-Path $work 'bad'
$rejected=$false
try { [Titanium.Trial.WindowsUpdate]::Stage($old,$bad,$files,$zip,('0'*64),$false) }
catch [System.IO.InvalidDataException] { $rejected=$true }
if (!$rejected -or (Test-Path -LiteralPath $bad)) {throw 'Bad digest accepted'}
$entry=$files.entries[0]
$before=$entry.path
$entry.path='../escape'
$rejected=$false
try { [Titanium.Trial.WindowsUpdate]::Stage($old,$bad,$files,$zip,$info.fullHash,$false) }
catch [System.IO.InvalidDataException] { $rejected=$true }
if (!$rejected -or (Test-Path -LiteralPath $bad)) {throw 'Unsafe file path accepted'}
$entry.path=$before
Write-Output 'PASS rejected incorrect digest and out-of-folder path'
if ($info.patchFrom -and $PreviousZip) {
    [IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path -LiteralPath $PreviousZip).Path,$old)
    if ((Get-Content -LiteralPath (Join-Path $old 'VERSION.txt'))[0] -ne $info.patchFrom) {throw 'Wrong base build'}
    $patch=(Resolve-Path -LiteralPath (Join-Path $ReleaseDir "Patch-from-$($info.patchFrom)-to-$($info.version).zip")).Path
    [Titanium.Trial.WindowsUpdate]::Stage($old,$patched,$files,$patch,$info.patchHash,$true)
    Write-Output "PASS patch from $($info.patchFrom) to $($info.version)"
    # Damage only the freshly extracted test fixture.
    $archive=[IO.Compression.ZipFile]::OpenRead($patch)
    $changed=$archive.Entries.FullName
    $archive.Dispose()
    $sample=$files.entries | Where-Object { $_.path -notin $changed } | Select-Object -First 1
    if (!$sample) { throw 'Expected at least one file unchanged by the patch' }
    [IO.File]::WriteAllText((Join-Path $old $sample.path),'damaged')
    $rejected=$false
    try { [Titanium.Trial.WindowsUpdate]::Stage($old,$bad,$files,$patch,$info.patchHash,$true) }
    catch [System.IO.InvalidDataException] { $rejected=$true }
    if (!$rejected) {throw 'Invalid baseline passed verification'}
    Write-Output 'PASS rejected damaged base, previous and standalone packages unchanged'
}
$resolved=(Resolve-Path -LiteralPath $work).Path
if ([IO.Path]::GetDirectoryName($resolved) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -and
    [IO.Path]::GetFileName($resolved) -match '^IronLegacyUpdateCheck-[a-f0-9]{32}$' -and $resolved -eq $work) {
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
