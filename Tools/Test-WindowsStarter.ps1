# Exercise the compiled starter with isolated receipts. No Unity process or real user profile.
[CmdletBinding()]
param([Parameter(Mandatory)][string]$Starter)
$ErrorActionPreference = 'Stop'
$assembly = [Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath $Starter).Path)
$method = $assembly.GetType('WindowsStarter').GetMethod('ResolvePlayer',[Reflection.BindingFlags]'NonPublic, Static')
$base = (New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ("Starter test " + [guid]::NewGuid().ToString('N')))).FullName
$player = (New-Item -ItemType Directory -Path "$base/Player").FullName
$store = (New-Item -ItemType Directory -Path "$base/Updates").FullName
function Assert-Player([string]$Expected, [string[]]$Flags = @()) {
    $actual = $method.Invoke($null,@($base,$store,$Flags))
    if ([IO.Path]::GetFullPath($actual) -ne $Expected) { throw "Expected $Expected but selected $actual" }
}
try {
    Set-Content "$player/VERSION.txt" -Value @('old','Commit test','SourceTime 10')
    Assert-Player $player
    $staged = (New-Item -ItemType Directory -Path "$base/Fixture/Game/TitaniumMan_Data" -Force).Parent.FullName
    Set-Content "$staged/VERSION.txt" -Value @('new','Commit test2','SourceTime 20')
    $entries = foreach ($name in 'TitaniumMan.exe','UnityPlayer.dll','TitaniumMan_Data/globalgamemanagers','VERSION.txt') {
        if ($name -ne 'VERSION.txt') { Set-Content -LiteralPath "$staged/$name" -Value 'Inert test data' }
        @{path=$name;hash=(Get-FileHash -LiteralPath "$staged/$name").Hash}
    }
    $manifest = "$base/Fixture/inventory.json"
    @{build='new';sourceTime=20;entries=$entries} | ConvertTo-Json -Depth 3 -Compress | Set-Content -LiteralPath $manifest -Encoding utf8NoBOM
    $key = (Get-FileHash -LiteralPath $manifest).Hash
    $selected = Join-Path $store $key
    Move-Item -LiteralPath "$base/Fixture" -Destination $selected
    $newer = Join-Path $selected 'Game'
    Set-Content "$store/selected.txt" -Value '../Fixture'
    Assert-Player $player
    Set-Content "$store/selected.txt" -Value $key
    Assert-Player $newer
    Assert-Player $newer
    Assert-Player $player @('-tmStay')
    Assert-Player $player @('-tmTrial')
    foreach ($time in 20,30) {
        Set-Content "$player/VERSION.txt" -Value @('bundled','Commit test',"SourceTime $time")
        Assert-Player $player
    }
    Set-Content "$player/VERSION.txt" -Value @('old','Commit test','SourceTime 10')
    Set-Content "$newer/UnityPlayer.dll" -Value 'Damaged'
    Assert-Player $player
    Set-Content "$newer/UnityPlayer.dll" -Value 'Inert test data'
    Assert-Player $newer
    Add-Content "$selected/inventory.json" -Value ' '
    Assert-Player $player
    'PASS direct start, offline, repeat, rollback, stale selection, invalid receipt, corrupt file and catalog'
}
finally {
    $parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
    $dir = Get-Item -LiteralPath $base
    if ($dir.Parent.FullName -eq $parent -and $dir.Name -match '^Starter test [a-f0-9]{32}$' -and !$dir.LinkType) {
        Remove-Item -LiteralPath $dir.FullName -Recurse -Force
    }
}
