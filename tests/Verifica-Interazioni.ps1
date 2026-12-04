$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $repo 'work'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Xaml.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/reference:'+(Join-Path $framework $_) }
& "$framework\csc.exe" /nologo /target:exe /platform:x86 "/win32manifest:$repo\outputs\Nota\src\app.manifest" "/reference:$scratch\Nota-next.exe" @refs "/out:$scratch\InteractionCheck.exe" (Join-Path $PSScriptRoot 'InteractionCheck.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione InteractionCheck fallita'}
& "$framework\csc.exe" /nologo /target:exe "/out:$scratch\IsolatedDesktop.exe" (Join-Path $PSScriptRoot 'IsolatedDesktop.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione desktop isolato fallita'}
& "$scratch\IsolatedDesktop.exe" "$scratch\InteractionCheck.exe"
$result=$LASTEXITCODE
Get-Content -LiteralPath (Join-Path $scratch 'interaction.log') -ErrorAction SilentlyContinue
if($result -ne 0){throw "Verifica interazioni fallita ($result)"}
