#requires -Version 7.0
# Make a release inventory and, when safe, a previous-version overlay ZIP.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][ValidatePattern('^v[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}$')][string]$Tag,
    [string]$PreviousInventory,
    [string]$OutDir = 'release-files'
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = [IO.Path]::GetFullPath($OutDir)
if (Test-Path -LiteralPath $root) { throw "Choose a fresh output directory." }
$work = Join-Path ([IO.Path]::GetTempPath()) ('TM-Update-' + [guid]::NewGuid().ToString('N'))
$current = Join-Path $work 'full'
[IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path -LiteralPath $Zip).Path, $current)
$version = Get-Content -LiteralPath (Join-Path $current 'VERSION.txt')
if ($version[0] -notmatch '^[a-zA-Z0-9._-]{1,64}$' -or $version[1] -notmatch '^Commit [a-f0-9]{40}$' -or
    $version[2] -notmatch '^SourceTime [0-9]+$' -or !(Test-Path -LiteralPath (Join-Path $current 'TitaniumMan.exe'))) {
    throw 'Unexpected player or version format.'
}
function Get-Inventory([string]$Directory) {
    $entries = [ordered]@{}
    foreach ($file in Get-ChildItem -LiteralPath $Directory -Recurse -File -Force) {
        $name = [IO.Path]::GetRelativePath($Directory, $file.FullName).Replace('\','/')
        $entries[$name] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    }
    return $entries
}

$files = Get-Inventory $current
[IO.Directory]::CreateDirectory($root) | Out-Null
$info = [ordered]@{ version=$Tag; commit=$version[1].Substring(7); sourceTime=[long]$version[2].Substring(11); patchFrom='' }
$info.fullName = [IO.Path]::GetFileName($Zip)
$info.fullHash = (Get-FileHash -LiteralPath $Zip).Hash
$info.patchHash = ''
if ($PreviousInventory) {
    $old = Get-Content -Raw -LiteralPath $PreviousInventory | ConvertFrom-Json -AsHashtable
    if ($old.Contains('entries')) {
        $old.files = @{}
        foreach ($entry in $old.entries) { $old.files.Add($entry.path, $entry.hash) }
    }
    if ($old.build -notmatch '^[a-zA-Z0-9._-]{1,64}$' -or $old.files.Count -lt 1) { throw 'Invalid previous inventory.' }
    if ($old.sourceTime -ge $info.sourceTime) { throw 'Choose a build newer than the last published version.' }
    $removed = @($old.files.Keys | Where-Object { !$files.Contains($_) })
    if (!$removed.Count) {
        $delta = Join-Path $work 'changed'
        [IO.Directory]::CreateDirectory($delta) | Out-Null
        foreach ($name in $files.Keys) {
            if ($files[$name] -eq $old.files[$name]) { continue }
            $target = Join-Path $delta $name
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
            [IO.File]::Copy((Join-Path $current $name), $target)
        }
        $patch = Join-Path $work "Patch-from-$($old.build)-to-$Tag.zip"
        [IO.Compression.ZipFile]::CreateFromDirectory($delta, $patch, [IO.Compression.CompressionLevel]::Optimal, $false)
        $verify = Join-Path $work 'verify'
        [IO.Compression.ZipFile]::ExtractToDirectory($patch, $verify)
        $overlay = Get-Inventory $verify
        foreach ($name in $overlay.Keys) { $old.files[$name] = $overlay[$name] }
        if ($old.files.Count -ne $files.Count) { throw 'Reconstructed file count mismatch.' }
        foreach ($name in $files.Keys) {
            if ($old.files[$name] -ne $files[$name]) { throw "Patch failed verification for $name" }
        }
        if ((Get-Item -LiteralPath $patch).Length -lt (Get-Item -LiteralPath $Zip).Length * 0.8) {
            $info.patchFrom = $old.build
            $info.patchHash = (Get-FileHash -LiteralPath $patch).Hash
            Copy-Item -LiteralPath $patch -Destination $root
        }
    }
}
$entries = foreach ($path in $files.Keys) { @{ path=$path; hash=$files[$path] } }
@{ build=$version[0]; sourceTime=$info.sourceTime; entries=@($entries) } | ConvertTo-Json -Depth 4 -Compress |
    Set-Content -Encoding utf8NoBOM -LiteralPath (Join-Path $root 'inventory.json')
$info.inventoryHash = (Get-FileHash -LiteralPath (Join-Path $root 'inventory.json')).Hash
$info | ConvertTo-Json -Compress | Set-Content -Encoding utf8NoBOM -LiteralPath (Join-Path $root 'update.json')
Get-ChildItem -LiteralPath $root | Select-Object Name,Length
$resolved = (Resolve-Path -LiteralPath $work).Path
if ([IO.Path]::GetDirectoryName($resolved) -eq [IO.Path]::TrimEndingDirectorySeparator([IO.Path]::GetTempPath()) -and
    [IO.Path]::GetFileName($resolved) -match '^TM-Update-[a-f0-9]{32}$' -and $resolved -eq $work) {
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
