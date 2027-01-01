# Developer-side installer builder. The resulting folder is ready to play offline.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Zip,
    [Parameter(Mandatory)][ValidatePattern('^[0-9a-fA-F]{64}$')][string]$Sha256,
    [Parameter(Mandatory)][string]$Destination,
    [Parameter(Mandatory)][string]$SdkRoot
)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Zip -PathType Leaf) -or (Get-FileHash -LiteralPath $Zip).Hash -ne $Sha256) {
    throw 'The Windows ZIP does not match its expected digest.'
}
$dotnet = Join-Path $SdkRoot 'dotnet.exe'
$compiler = Get-ChildItem -Path (Join-Path $SdkRoot 'sdk/*/Roslyn/bincore/csc.dll') |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (!$compiler -or !(Test-Path -LiteralPath $dotnet)) { throw 'Supply a .NET SDK root with Roslyn.' }
if (Test-Path -LiteralPath $Destination) { throw 'Use a fresh destination. Existing games are never overwritten.' }
$stage = (New-Item -ItemType Directory -Path $Destination).FullName
$player = Join-Path $stage 'Player'
[IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path -LiteralPath $Zip).Path, $player)
foreach ($name in 'TitaniumMan.exe','VERSION.txt','UnityPlayer.dll','TitaniumMan_Data/globalgamemanagers') {
    if (!(Test-Path -LiteralPath (Join-Path $player $name) -PathType Leaf)) { throw "Incomplete player, missing $name" }
}

# Target the Windows .NET Framework independently of the editor and its SDK.
$framework = Join-Path $env:windir 'Microsoft.NET/Framework64/v4.0.30319'
$refs = 'mscorlib','System','System.Core','System.Runtime.Serialization','System.Xml','System.IO.Compression','System.Windows.Forms' |
    ForEach-Object { '/reference:' + (Join-Path $framework "$_.dll") }
$output = Join-Path $stage 'TitaniumMan.exe'
$icon = [Drawing.Icon]::ExtractAssociatedIcon((Join-Path $player 'TitaniumMan.exe'))
$ico = Join-Path $stage 'Starter.ico'
$stream = [IO.File]::Create($ico)
try { $icon.Save($stream) } finally { $stream.Dispose(); $icon.Dispose() }
$shared = Join-Path $PSScriptRoot '../Game/Assets/Trial/WindowsUpdate.cs'
& $dotnet $compiler.FullName /nologo /noconfig /nostdlib /langversion:9 /optimize+ /target:winexe /platform:x64 /deterministic "/out:$output" "/win32icon:$ico" @refs (Join-Path $PSScriptRoot 'WindowsStarter.cs') $shared
if ($LASTEXITCODE -ne 0) { throw 'Starter compilation failed.' }
Remove-Item -LiteralPath $ico
Write-Output $output
