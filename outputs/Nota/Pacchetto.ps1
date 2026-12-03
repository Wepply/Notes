param([string]$Destination = (Join-Path $PSScriptRoot 'dist'))
$ErrorActionPreference='Stop'
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$exe=Join-Path $Destination 'Nota.exe'
& (Join-Path $PSScriptRoot 'Compila.ps1') -OutputPath $exe
Copy-Item -LiteralPath $exe -Destination (Join-Path $Destination 'Nota-Setup.exe') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Nota.exe.config') -Destination ($exe+'.config') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LEGGIMI.txt') -Destination (Join-Path $Destination 'LEGGIMI.txt') -Force
Compress-Archive -LiteralPath $exe,($exe+'.config'),(Join-Path $Destination 'LEGGIMI.txt') -DestinationPath (Join-Path $Destination 'Nota-portatile.zip') -Force
Get-Item -LiteralPath (Join-Path $Destination 'Nota-Setup.exe'),(Join-Path $Destination 'Nota-portatile.zip') | Select-Object Name,Length
