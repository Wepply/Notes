param([string]$CandidatePath)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $repo 'work'
New-Item -ItemType Directory -Force -Path $scratch | Out-Null
if(-not $CandidatePath){$CandidatePath=Join-Path $scratch 'Nota-next.exe'; & (Join-Path $repo 'outputs\Nota\Compila.ps1') -OutputPath $CandidatePath}
$candidate=(Resolve-Path -LiteralPath $CandidatePath).Path
# Keep the referenced assembly next to the test executable so the CLR finds it.
$copy=Join-Path $scratch ([IO.Path]::GetFileName($candidate))
if($candidate -ne $copy){Copy-Item -LiteralPath $candidate -Destination $copy -Force}
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Web.Extensions.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Xaml.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/reference:'+(Join-Path $framework $_) }
$program=Join-Path $scratch 'UpdateCheck.exe'
& "$framework\csc.exe" /nologo /target:exe /platform:x86 "/reference:$copy" @refs "/out:$program" (Join-Path $PSScriptRoot 'UpdateCheck.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione controlli aggiornamento fallita'}
& $program
if($LASTEXITCODE -ne 0){throw 'Verifica aggiornamenti fallita'}
