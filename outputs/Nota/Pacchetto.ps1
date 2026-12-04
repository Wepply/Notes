param([string]$Destination = (Join-Path $PSScriptRoot 'dist'), [string]$ReleaseName = '4.0.2', [string]$CandidatePath)
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$exe=Join-Path $Destination 'Nota.exe'
if($CandidatePath){
    $info=[Diagnostics.FileVersionInfo]::GetVersionInfo((Resolve-Path -LiteralPath $CandidatePath).Path)
    if($info.ProductName -ne 'Nota' -or $info.ProductVersion -cne $ReleaseName){throw 'Il candidato non corrisponde al nome della release'}
    if([IO.Path]::GetFullPath($CandidatePath) -ne [IO.Path]::GetFullPath($exe)){Copy-Item -LiteralPath $CandidatePath -Destination $exe -Force}
}else{& (Join-Path $PSScriptRoot 'Compila.ps1') -OutputPath $exe -ReleaseName $ReleaseName}
Copy-Item -LiteralPath $exe -Destination (Join-Path $Destination 'Nota-Setup.exe') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Nota.exe.config') -Destination ($exe+'.config') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LEGGIMI.txt') -Destination (Join-Path $Destination 'LEGGIMI.txt') -Force
Compress-Archive -LiteralPath $exe,($exe+'.config'),(Join-Path $Destination 'LEGGIMI.txt') -DestinationPath (Join-Path $Destination 'Nota-portatile.zip') -Force
Copy-Item -LiteralPath (Join-Path $Destination 'Nota-portatile.zip') -Destination (Join-Path $Destination 'Nota-update.zip') -Force
@('Nota-Setup.exe','Nota-portatile.zip','Nota-update.zip') | ForEach-Object { $hash=Get-FileHash -LiteralPath (Join-Path $Destination $_) -Algorithm SHA256; $hash.Hash.ToLowerInvariant()+'  '+$_ } | Set-Content -LiteralPath (Join-Path $Destination 'SHA256SUMS.txt') -Encoding ascii
Get-Item -LiteralPath (Join-Path $Destination 'Nota-Setup.exe'),(Join-Path $Destination 'Nota-portatile.zip'),(Join-Path $Destination 'Nota-update.zip') | Select-Object Name,Length
