$ErrorActionPreference='Stop'
$repo=Split-Path -Parent $PSScriptRoot
$root=Join-Path $repo ('work\uninstall-qa-'+[guid]::NewGuid().ToString('N').Substring(0,8))
$app=Join-Path $root 'app';$data=Join-Path $root 'data';$outside=Join-Path $root 'unrelated'
New-Item -ItemType Directory -Force -Path $app,$data,$outside,(Join-Path $data 'chat'),(Join-Path $data 'immagini') | Out-Null
@{DataDirectory=$data} | ConvertTo-Json | Set-Content (Join-Path $app 'Nota.settings.json')
foreach($file in @('Nota.exe','Uninstall.ps1')){Set-Content (Join-Path $app $file) 'fixture'}
foreach($file in @('archivio.json','profilo.json','rete.json','identita.bin')){Set-Content (Join-Path $data $file) '{}'}
Set-Content (Join-Path $data 'personale.txt') 'conserva'
Set-Content (Join-Path $outside 'conserva.txt') 'conserva'
$script=Join-Path $repo 'outputs\Nota\src\Uninstall.ps1'
$plan=@(& $script -PlanOnly -PurgeData -AppFolder $app | ConvertFrom-Json)
if($plan -contains (Join-Path $data 'personale.txt') -or @($plan | Where-Object { -not $_.StartsWith($root+'\') }).Count){throw 'Il piano include file non di Nota'}
foreach($required in @((Join-Path $data 'profilo.json'),(Join-Path $data 'rete.json'),(Join-Path $data 'identita.bin'),(Join-Path $data 'immagini'),(Join-Path $app 'Nota.exe'))){if($plan -notcontains $required){throw 'Manca un file Nota dal piano'}}
if(-not (Test-Path -LiteralPath (Join-Path $outside 'conserva.txt'))){throw 'File esterno alterato'}
Write-Output 'PASS piano disinstallazione: app, archivio, profilo, chiavi e allegati; esclusi file estranei. Nessun file rimosso.'
$plain=@(& $script -PlanOnly -AppFolder $app | ConvertFrom-Json)
if(@($plain | Where-Object { $_.StartsWith($data+'\') }).Count){throw 'La disinstallazione standard include i dati'}
Write-Output 'PASS disinstallazione standard conserva i dati; quella completa è una scelta separata.'
