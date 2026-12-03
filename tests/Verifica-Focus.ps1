# Native focus test on a separate, never displayed Win32 desktop.
# No SwitchDesktop, SendInput, mouse control or real note data.
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $repo 'work'
$candidate=Join-Path $scratch 'Nota-next.exe'
if(-not (Test-Path -LiteralPath $candidate)){throw 'Esegui prima Verifica-UI.ps1 per preparare il binario.'}
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Xaml.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/reference:'+(Join-Path $framework $_) }
& "$framework\csc.exe" /nologo /target:exe /platform:x86 "/win32manifest:$repo\outputs\Nota\src\app.manifest" "/reference:$candidate" @refs "/out:$scratch\NativeFocusCheck.exe" (Join-Path $PSScriptRoot 'NativeFocusCheck.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione NativeFocusCheck fallita'}
& "$framework\csc.exe" /nologo /target:exe "/out:$scratch\IsolatedDesktop.exe" (Join-Path $PSScriptRoot 'IsolatedDesktop.cs')
if($LASTEXITCODE -ne 0){throw 'Compilazione desktop isolato fallita'}
& "$scratch\IsolatedDesktop.exe" "$scratch\NativeFocusCheck.exe"
$result=$LASTEXITCODE
Get-Content -LiteralPath (Join-Path $scratch 'native-focus.log') -ErrorAction SilentlyContinue
if($result -ne 0){throw "Verifica focus isolato fallita ($result)"}
