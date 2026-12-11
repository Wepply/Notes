$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
& "$fx\csc.exe" /nologo /target:exe /platform:x86 "/r:$repo\work\Nota-next.exe" /r:System.dll /r:System.Core.dll /r:System.Security.dll /r:System.Web.Extensions.dll "/out:$repo\work\WeSuiteCheck.exe" "$repo\tests\WeSuiteCheck.cs"
if($LASTEXITCODE -ne 0){throw 'Bridge check compilation failed'}
& "$repo\work\WeSuiteCheck.exe"
if($LASTEXITCODE -ne 0){throw 'Bridge tests failed'}
