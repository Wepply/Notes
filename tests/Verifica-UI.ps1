param([ValidateSet('MessageCheck','VisualCheck','LayoutCheck','SharePickerCheck','PolishCheck','ChatMenuCheck','MotionCheck','FlowCheck','DesktopCheck','RefinementCheck','PlatformCheck','SocialUiCheck','RetentionCheck','ExperienceCheck','BarLayoutCheck','OrbPreviewCheck')][string[]]$Checks=@('MessageCheck','VisualCheck','LayoutCheck','SharePickerCheck','PolishCheck','ChatMenuCheck','MotionCheck','FlowCheck','DesktopCheck','RefinementCheck','PlatformCheck','SocialUiCheck','RetentionCheck','ExperienceCheck','BarLayoutCheck','OrbPreviewCheck'))
$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$scratch=Join-Path $repo 'work'
New-Item -ItemType Directory -Force -Path $scratch | Out-Null
$candidate=Join-Path $scratch 'Nota-next.exe'
& (Join-Path $repo 'outputs\Nota\Compila.ps1') -OutputPath $candidate
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs=@('System.dll','System.Core.dll','System.Xaml.dll','WPF\UIAutomationTypes.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll') | ForEach-Object { '/reference:'+(Join-Path $framework $_) }
foreach($check in $Checks) {
    $program=Join-Path $scratch ($check+'.exe')
    & "$framework\csc.exe" /nologo /target:exe /platform:x86 "/win32manifest:$repo\outputs\Nota\src\app.manifest" "/reference:$candidate" @refs "/out:$program" (Join-Path $PSScriptRoot ($check+'.cs'))
    if($LASTEXITCODE -ne 0){throw "Compilazione $check fallita"}
    & $program
    if($LASTEXITCODE -ne 0){throw "Verifica $check fallita"}
}
Write-Host 'Controlli UI completati fuori schermo; immagini di verifica in work.'
