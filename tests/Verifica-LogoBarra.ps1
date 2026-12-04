$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $repo 'work'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Xaml.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/reference:'+(Join-Path $framework $_) }
& "$framework\csc.exe" /nologo /target:exe /platform:x86 "/win32manifest:$repo\outputs\Nota\src\app.manifest" "/reference:$scratch\Nota-next.exe" @refs "/out:$scratch\NativeOrbCheck.exe" (Join-Path $PSScriptRoot 'NativeOrbCheck.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione NativeOrbCheck fallita'}
& "$framework\csc.exe" /nologo /target:exe "/out:$scratch\IsolatedDesktop.exe" (Join-Path $PSScriptRoot 'IsolatedDesktop.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione desktop isolato fallita'}
& "$scratch\IsolatedDesktop.exe" "$scratch\NativeOrbCheck.exe"
$result=$LASTEXITCODE
Get-Content -LiteralPath (Join-Path $scratch 'native-orb.log') -ErrorAction SilentlyContinue
if($result -ne 0){throw "Verifica logo e anteprime fallita ($result)"}
