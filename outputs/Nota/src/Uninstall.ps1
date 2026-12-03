param([int]$WaitFor)
$ErrorActionPreference='Stop'
if($WaitFor){try{Get-Process -Id $WaitFor -ErrorAction Stop | Wait-Process -Timeout 15}catch{}}
$folder=[IO.Path]::GetFullPath($PSScriptRoot)
$registration='HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Nota'
$registered=(Get-ItemProperty -LiteralPath $registration).InstallLocation
if([IO.Path]::GetFullPath($registered).TrimEnd('\') -ne $folder.TrimEnd('\')){throw 'La registrazione non corrisponde alla cartella di Nota.'}
$executable=Join-Path $folder 'Nota.exe'
$running=@(Get-Process Nota -ErrorAction SilentlyContinue | Where-Object Path -eq $executable)
if($running.Count){throw 'Nota è ancora aperta: chiudila dall’area di notifica e riprova.'}
$shortcut=Join-Path ([Environment]::GetFolderPath('Programs')) 'Nota.lnk'
if(Test-Path -LiteralPath $shortcut){$shell=New-Object -ComObject WScript.Shell;$link=$shell.CreateShortcut($shortcut);if($link.TargetPath -eq $executable){Remove-Item -LiteralPath $shortcut};[Runtime.InteropServices.Marshal]::FinalReleaseComObject($link)|Out-Null;[Runtime.InteropServices.Marshal]::FinalReleaseComObject($shell)|Out-Null}
foreach($name in @('Nota.exe','Nota.exe.config','Nota.exe.previous','Nota.settings.json','Uninstall.ps1')){ $target=[IO.Path]::GetFullPath((Join-Path $folder $name));if([IO.Path]::GetDirectoryName($target) -ne $folder){throw 'Destinazione non valida'};if(Test-Path -LiteralPath $target){Remove-Item -LiteralPath $target}}
Remove-Item -LiteralPath $registration
if(@(Get-ChildItem -LiteralPath $folder -Force).Count -eq 0){Remove-Item -LiteralPath $folder}
