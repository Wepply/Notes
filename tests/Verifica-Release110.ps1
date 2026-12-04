param([switch]$Native)
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $repo 'work'
$candidate=Join-Path $scratch 'Nota-next.exe'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Xaml.dll','WPF\UIAutomationClient.dll','WPF\UIAutomationTypes.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/reference:'+(Join-Path $framework $_) }
$name=if($Native){'NativeRelease110Check'}else{'Release110Check'}
& "$framework\csc.exe" /nologo /target:exe /platform:x86 "/win32manifest:$repo\outputs\Nota\src\app.manifest" "/reference:$candidate" @refs "/out:$scratch\$name.exe" (Join-Path $PSScriptRoot ($name+'.cs'))
if($LASTEXITCODE -ne 0){throw 'Release verification build failed'}
Copy-Item -LiteralPath "$repo\outputs\Nota\Nota.exe.config" -Destination "$scratch\$name.exe.config" -Force
if($Native){
    & "$framework\csc.exe" /nologo /target:exe "/out:$scratch\IsolatedDesktop.exe" (Join-Path $PSScriptRoot 'IsolatedDesktop.cs')
    if($LASTEXITCODE -ne 0){throw 'Isolated desktop build failed'}
    & "$scratch\IsolatedDesktop.exe" "$scratch\$name.exe"
    $result=$LASTEXITCODE
    Get-Content -LiteralPath "$scratch\native-release110.log"
}else{& "$scratch\$name.exe"; $result=$LASTEXITCODE}
if($result -ne 0){throw "Release verification failed ($result)"}
