$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
& "$framework\csc.exe" /nologo /target:exe /platform:x86 "/reference:$repo\work\Nota-next.exe" "/out:$repo\work\NetworkCheck.exe" (Join-Path $PSScriptRoot 'NetworkCheck.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione NetworkCheck fallita'}
& "$repo\work\NetworkCheck.exe"
if($LASTEXITCODE -ne 0){throw 'Verifica rete fallita'}
