# Real update and rollback on a never displayed Windows desktop, synthetic data only.
param([string]$CandidatePath)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $repo 'work'
if(-not $CandidatePath){$CandidatePath=Join-Path $scratch 'Nota-next.exe'}
$candidate=(Resolve-Path -LiteralPath $CandidatePath).Path
$copy=Join-Path $scratch ([IO.Path]::GetFileName($candidate))
if($candidate -ne $copy){Copy-Item -LiteralPath $candidate -Destination $copy -Force}
$info=[Diagnostics.FileVersionInfo]::GetVersionInfo($candidate)
$name=$info.ProductVersion
if($name -notmatch '^(?:Nota\s+)?v?\d{1,5}\.\d{1,5}(?:\.\d{1,5})?(?:\.\d{1,5})?$'){throw 'Nome versione non valido'}
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Web.Extensions.dll') | ForEach-Object { '/reference:'+(Join-Path $framework $_) }
$probe=Join-Path $scratch 'FailedUpdate.cs'
@"
using System.Reflection;
[assembly:AssemblyProduct("Nota")]
[assembly:AssemblyInformationalVersion("$name")]
class FailedUpdate { static int Main(){return 1;} }
"@ | Set-Content -LiteralPath $probe -Encoding UTF8
& "$framework\csc.exe" /nologo /target:winexe /platform:x86 "/out:$scratch\FailedUpdate.exe" $probe
if($LASTEXITCODE -ne 0){throw 'Compilazione candidato fallito di prova non riuscita'}
& "$framework\csc.exe" /nologo /target:exe /platform:x86 "/reference:$copy" @refs "/out:$scratch\NativeUpdateCheck.exe" (Join-Path $PSScriptRoot 'NativeUpdateCheck.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione test riavvio fallita'}
& "$framework\csc.exe" /nologo /target:exe "/out:$scratch\IsolatedDesktop.exe" (Join-Path $PSScriptRoot 'IsolatedDesktop.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione desktop isolato fallita'}
& "$scratch\IsolatedDesktop.exe" "$scratch\NativeUpdateCheck.exe"
$result=$LASTEXITCODE
Get-Content -LiteralPath (Join-Path $scratch 'native-update.log') -ErrorAction SilentlyContinue
if($result -ne 0){throw "Verifica riavvio isolato fallita ($result)"}
