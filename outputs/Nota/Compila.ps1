param([string]$OutputPath = (Join-Path $PSScriptRoot 'Nota.exe'), [string]$ReleaseName = '1.1.0')
$ErrorActionPreference = 'Stop'
$base = $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
$refs = @('System.dll','System.Core.dll','System.Xml.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Security.dll','System.Web.Extensions.dll','System.Drawing.dll','System.Windows.Forms.dll','WPF\WindowsBase.dll','WPF\PresentationCore.dll','WPF\PresentationFramework.dll','System.Xaml.dll','System.Runtime.WindowsRuntime.dll','WPF\UIAutomationClient.dll','WPF\UIAutomationTypes.dll') | ForEach-Object { '/reference:' + (Join-Path $framework $_) }
$sdk = Get-ChildItem -LiteralPath 'C:\Program Files (x86)\Windows Kits\10\UnionMetadata' -Filter Windows.winmd -Recurse | Where-Object {$_.Directory.Name -match '^10\.0\.\d+\.0$'} | Sort-Object { [version]$_.Directory.Name } -Descending | Select-Object -First 1
if(-not $sdk){throw 'Windows SDK not found'}
$refs += '/reference:' + $sdk.FullName
if($ReleaseName -notmatch '^(?:Nota\s+)?v?(\d{1,5})\.(\d{1,5})(?:\.(\d{1,5}))?(?:\.(\d{1,5}))?$'){throw 'Invalid release name: use 1.1.0, v1.1.0 or Nota 1.1.0'}
$parts=1..4 | ForEach-Object { if($Matches.ContainsKey($_)){[int]$Matches[$_]}else{0} }
if(@($parts | Where-Object {$_ -gt 65534}).Count){throw 'Version number out of range'}
$version = $parts -join '.'
$metadata=Join-Path ([IO.Path]::GetTempPath()) ('Nota-version-'+[guid]::NewGuid().ToString('N')+'.cs')
@"
using System.Reflection;
[assembly:AssemblyTitle("Nota")]
[assembly:AssemblyProduct("Nota")]
[assembly:AssemblyVersion("$version")]
[assembly:AssemblyFileVersion("$version")]
[assembly:AssemblyInformationalVersion("$ReleaseName")]
"@ | Set-Content -LiteralPath $metadata -Encoding UTF8

foreach($name in @('System.Runtime','System.Runtime.InteropServices.WindowsRuntime','System.ObjectModel')) {
    $assembly = Get-ChildItem -LiteralPath (Join-Path $env:WINDIR ('Microsoft.NET\assembly\GAC_MSIL\' + $name)) -Recurse -Filter ($name + '.dll') | Select-Object -First 1
    $refs += '/reference:' + $assembly.FullName
}
$brandBuilder = Join-Path ([System.IO.Path]::GetTempPath()) ('Nota-brand-' + [guid]::NewGuid().ToString('N') + '.exe')
& $csc /nologo /target:exe "/out:$brandBuilder" @refs "$base\src\BuildBrand.cs"
if ($LASTEXITCODE -ne 0) { throw 'Brand tool compilation failed' }
& $brandBuilder "$base\Assets"
if ($LASTEXITCODE -ne 0) { throw 'Brand asset generation failed' }
Remove-Item -LiteralPath $brandBuilder
& $csc /nologo /target:winexe /platform:x86 /optimize+ /main:Nota.Program "/out:$OutputPath" "/win32icon:$base\Assets\Nota.ico" "/win32manifest:$base\src\app.manifest" "/resource:$base\src\Main.xaml,Main.xaml" "/resource:$base\src\Uninstall.ps1,Uninstall.ps1" "/resource:$base\src\Entry.xaml,Entry.xaml" "/resource:$base\Assets\Brand.xaml,Brand.xaml" "/resource:$base\Assets\Nota.ico,Nota.ico" "/resource:$base\Assets\Claude.png,Claude.png" "/resource:$base\Assets\Teams.png,Teams.png" "/resource:$base\Assets\Nota-light.ico,Nota-light.ico" @refs "$metadata" "$base\src\Updates.cs" "$base\src\UpdateInstaller.cs" "$base\src\UpdateUI.cs" "/resource:$base\src\Strings.it.json,Strings.it.json" "$base\src\Localization.cs" "$base\src\Model.cs" "$base\src\WeSuiteBridge.cs" "$base\..\..\shared\Workspace.cs" "$base\src\ArchiveCodec.cs" "$base\src\NetworkModels.cs" "$base\src\Storage.cs" "$base\src\App.cs" "$base\src\WeSuiteUI.cs" "$base\src\Appearance.cs" "$base\src\AppearanceSettings.cs" "$base\src\LanguageUI.cs" "$base\src\Dialogs.cs" "$base\src\ImagePicker.cs" "$base\src\WindowSupport.cs" "$base\src\Locations.cs" "$base\src\WeSuiteLocation.cs" "$base\src\LocationDialogs.cs" "$base\src\MessageActions.cs" "$base\src\ChatOrganization.cs" "$base\src\ChatDragMarker.cs" "$base\src\Sharing.cs" "$base\src\CodexSharing.cs" "$base\src\ShareAutomation.cs" "$base\src\TeamsSharing.cs" "$base\src\WindowLayout.cs" "$base\src\WindowMotion.cs" "$base\src\UiMotion.cs" "$base\src\ConversationFlow.cs" "$base\src\FluidControls.cs" "$base\src\DesktopMode.cs" "$base\src\Integrations.cs" "$base\src\ShareConfirmation.cs" "$base\src\Nearby.cs" "$base\src\Installation.cs" "$base\src\NetworkTransport.cs" "$base\src\NetworkSync.cs" "$base\src\NetworkUI.cs" "$base\src\NetworkRecovery.cs" "$base\src\Experience.cs" "$base\src\MediaGallery.cs" "$base\src\ActionCustomization.cs" "$base\src\DesktopNotifications.cs"
Remove-Item -LiteralPath $metadata
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$tests = Join-Path ([System.IO.Path]::GetTempPath()) ('Nota-tests-' + [guid]::NewGuid().ToString('N') + '.exe')
& $csc /nologo /target:exe /main:Nota.Tests "/out:$tests" @refs "/resource:$base\src\Strings.it.json,Strings.it.json" "$base\src\Localization.cs" "$base\src\Model.cs" "$base\src\WeSuiteBridge.cs" "$base\..\..\shared\Workspace.cs" "$base\src\ArchiveCodec.cs" "$base\src\NetworkModels.cs" "$base\src\Storage.cs" "$base\src\Tests.cs" "$base\src\Locations.cs" "$base\src\WeSuiteLocation.cs"
if ($LASTEXITCODE -ne 0) { throw 'Test build failed' }
& $tests
if ($LASTEXITCODE -ne 0) { throw 'Tests failed' }
Remove-Item -LiteralPath $tests
Write-Host 'Nota.exe built and verified.'
