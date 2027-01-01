param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
$compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$speech=Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Speech" -Filter System.Speech.dll -Recurse |
    Select-Object -First 1
if (!$speech) { throw 'Missing Windows desktop speech assembly.' }
& $compiler /nologo /target:exe /platform:x64 /optimize+ "/out:$Output\IronVoice.exe" "/reference:$($speech.FullName)" /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll "$PSScriptRoot\VoiceHost.cs" "$PSScriptRoot\LocalAnswers.cs"
if ($LASTEXITCODE) { throw 'Windows speech helper compilation failed.' }
