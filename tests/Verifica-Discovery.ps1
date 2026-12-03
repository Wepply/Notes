# Read installed package manifests and exercise UDP on loopback only.
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $repo 'work'
$candidate=Join-Path $scratch 'Nota-next.exe'
if(-not (Test-Path -LiteralPath $candidate)){throw 'Esegui prima Verifica-UI.ps1.'}
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
& "$framework\csc.exe" /nologo /target:exe /platform:x86 "/reference:$candidate" "/out:$scratch\DiscoveryCheck.exe" (Join-Path $PSScriptRoot 'DiscoveryCheck.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione DiscoveryCheck fallita'}
& "$scratch\DiscoveryCheck.exe"
if($LASTEXITCODE -ne 0){throw 'Verifica discovery fallita'}
