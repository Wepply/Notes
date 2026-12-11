param([string]$CandidatePath)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
if(-not $CandidatePath){$CandidatePath=Join-Path $repo 'work\Nota-next.exe'}
$candidate=(Resolve-Path -LiteralPath $CandidatePath).Path
$scratch=Join-Path $repo 'work'
New-Item -ItemType Directory -Force -Path $scratch | Out-Null
$copy=Join-Path $scratch ([IO.Path]::GetFileName($candidate))
if($candidate -ne $copy){Copy-Item -LiteralPath $candidate -Destination $copy -Force}
$fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Security.dll','System.Web.Extensions.dll','System.Xaml.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object {'/r:'+(Join-Path $fx $_)}
foreach($check in @('WeSuiteCheck','WeSuiteUiCheck')){
    & "$fx\csc.exe" /nologo /target:exe /platform:x86 "/r:$copy" @refs "/out:$scratch\$check.exe" "$repo\tests\$check.cs"
    if($LASTEXITCODE -ne 0){throw "$check compilation failed"}
    & "$scratch\$check.exe"
    if($LASTEXITCODE -ne 0){throw "$check failed"}
}
