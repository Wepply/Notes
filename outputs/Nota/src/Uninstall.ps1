param([int]$WaitFor,[switch]$PurgeData,[switch]$PlanOnly,[string]$AppFolder=$PSScriptRoot)
$ErrorActionPreference='Stop'
$folder=[IO.Path]::GetFullPath($AppFolder).TrimEnd('\')
function Assert-DirectPath([string]$Path) {
    $current=[IO.DirectoryInfo]::new([IO.Path]::GetFullPath($Path))
    while($current){if($current.Exists -and ($current.Attributes -band [IO.FileAttributes]::ReparsePoint)){throw 'Collegamento o junction: rimozione interrotta.'};$current=$current.Parent}
}
Assert-DirectPath $folder
$registration='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Nota'
if(-not $PlanOnly){
    $registered=(Get-ItemProperty -LiteralPath $registration).InstallLocation
    if([IO.Path]::GetFullPath($registered).TrimEnd('\') -ne $folder){throw 'Registrazione differente dalla cartella di Nota.'}
    if($WaitFor){try{Get-Process -Id $WaitFor -ErrorAction Stop | Wait-Process -Timeout 15}catch{}}
    if(@(Get-Process Nota -ErrorAction SilentlyContinue | Where-Object Path -eq (Join-Path $folder 'Nota.exe')).Count){throw 'Nota è ancora aperta.'}
}
$plan=[Collections.Generic.List[string]]::new()
foreach($name in @('Nota.exe','Nota.exe.config','Nota.exe.previous','Nota.settings.json','Nota.settings.json.tmp','Uninstall.ps1','errore-avvio.txt')){
    $target=[IO.Path]::GetFullPath((Join-Path $folder $name));if([IO.Path]::GetDirectoryName($target) -ne $folder){throw 'Percorso non valido'};if(Test-Path -LiteralPath $target){$plan.Add($target)}
}
$data=$null
if($PurgeData){
    $settings=Get-Content -LiteralPath (Join-Path $folder 'Nota.settings.json') -Raw | ConvertFrom-Json
    $data=$settings.DataDirectory
    if(-not [IO.Path]::IsPathRooted($data)){$data=Join-Path $folder $data}
    $data=[IO.Path]::GetFullPath($data).TrimEnd('\');Assert-DirectPath $data
    if($data -eq [IO.Path]::GetPathRoot($data).TrimEnd('\') -or -not ((Test-Path -LiteralPath (Join-Path $data 'archivio.json')) -or (Test-Path -LiteralPath (Join-Path $data 'note.json')))){throw 'Archivio Nota non riconosciuto: nessun dato cancellato.'}
    foreach($item in Get-ChildItem -LiteralPath $data -Force){
        if($item.Name -match '^(archivio|impostazioni|profilo|rete|note)\.json(\.bak|\.tmp|\.corrotto-[0-9]+)?$|^note\.(legacy-[0-9]+|migrato-v1)\.json$|^identita\.bin$|^note.*\.nota-backup$' -or ($item.PSIsContainer -and $item.Name -in @('chat','bozze','immagini','.pending'))){
            $resolved=[IO.Path]::GetFullPath($item.FullName)
            if(-not $resolved.StartsWith($data+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Destinazione fuori archivio'}
            if($item.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Collegamento presente: rimozione interrotta.'}
            if($item.PSIsContainer){foreach($child in Get-ChildItem -LiteralPath $resolved -Force -Recurse){if($child.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Collegamento presente: rimozione interrotta.'}}}
            $plan.Add($resolved)
        }
    }
    $cacheBase=Join-Path ([IO.Path]::GetTempPath()) 'Nota-Cache'
    if(Test-Path -LiteralPath $cacheBase){
        Assert-DirectPath $cacheBase
        $sha=[Security.Cryptography.SHA256]::Create()
        $hash=[BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($data.ToUpperInvariant()))).Replace('-','').Substring(0,16)
        $sha.Dispose()
        foreach($cache in Get-ChildItem -LiteralPath $cacheBase -Directory){if($cache.Name -match ('^'+$hash+'-[0-9]+$')){Assert-DirectPath $cache.FullName;foreach($child in Get-ChildItem -LiteralPath $cache.FullName -Recurse -Force){if($child.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Cache con collegamenti: rimozione interrotta'}};$plan.Add($cache.FullName)}}
    }
}
$updates=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Nota\Updates'
if(Test-Path -LiteralPath $updates){
    Assert-DirectPath $updates
    $targetExe=Join-Path $folder 'Nota.exe'
    foreach($stage in Get-ChildItem -LiteralPath $updates -Directory){
        if($stage.Name -notmatch '^[a-f0-9]{32}$'){continue}
        Assert-DirectPath $stage.FullName
        $jobFile=Join-Path $stage.FullName 'job.json'
        if(-not (Test-Path -LiteralPath $jobFile) -or (Get-Item -LiteralPath $jobFile).Length -gt 32768){continue}
        try{$job=Get-Content -LiteralPath $jobFile -Raw | ConvertFrom-Json}catch{continue}
        if($job.Target -ne $targetExe){continue}
        if(-not $PlanOnly -and @(Get-Process UpdateHost -ErrorAction SilentlyContinue | Where-Object Path -eq (Join-Path $stage.FullName 'UpdateHost.exe')).Count){throw 'Attendi la fine degli aggiornamenti prima di disinstallare.'}
        foreach($child in Get-ChildItem -LiteralPath $stage.FullName -Recurse -Force){if($child.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Cache aggiornamenti con collegamenti: rimozione interrotta'}}
        $plan.Add($stage.FullName)
    }
    $sha=[Security.Cryptography.SHA256]::Create()
    $resultName=[BitConverter]::ToString($sha.ComputeHash([Text.Encoding]::UTF8.GetBytes($targetExe.ToUpperInvariant()))).Replace('-','')+'.json'
    $sha.Dispose()
    $resultPath=Join-Path $updates $resultName
    if(Test-Path -LiteralPath $resultPath){$plan.Add($resultPath)}
}
if($PlanOnly){$plan.ToArray() | ConvertTo-Json;exit 0}
$exe=Join-Path $folder 'Nota.exe'
$shortcut=Join-Path ([Environment]::GetFolderPath('Programs')) 'Nota.lnk'
if(Test-Path -LiteralPath $shortcut){$shell=New-Object -ComObject WScript.Shell;$link=$shell.CreateShortcut($shortcut);if($link.TargetPath -eq $exe){Remove-Item -LiteralPath $shortcut};[Runtime.InteropServices.Marshal]::FinalReleaseComObject($link)|Out-Null;[Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell)|Out-Null}
foreach($target in $plan){if(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target -Recurse -Force}}
Remove-Item -LiteralPath $registration
foreach($directory in @($data,$folder,$updates)){if($directory -and (Test-Path -LiteralPath $directory) -and @(Get-ChildItem -LiteralPath $directory -Force).Count -eq 0){Remove-Item -LiteralPath $directory}}
if($PurgeData){$parent=Split-Path -Parent $data;if($parent -eq (Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'Nota') -and @(Get-ChildItem -LiteralPath $parent -Force).Count -eq 0){Remove-Item -LiteralPath $parent}}
