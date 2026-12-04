$ErrorActionPreference = 'Stop'
$edo = Read-Host 'Pasta raiz do EDOPro (Enter para C:\ProjectIgnis)'
if ([string]::IsNullOrWhiteSpace($edo)) { $edo = 'C:\ProjectIgnis' }
if (!(Test-Path (Join-Path $edo 'EDOPro.exe')) -or !(Test-Path (Join-Path $edo 'WindBot'))) { throw 'Selecione a raiz do EDOPro com WindBot.' }
if (Get-Process -Name EDOPro,EDOPro-campanha,ygoprodll,Campanha -ErrorAction SilentlyContinue) { throw 'Feche o EDOPro e a Campanha primeiro.' }
$src = Join-Path $PSScriptRoot 'EDOPro-campanha.exe'
if (!(Test-Path $src)) { throw 'Extraia o artefato EDOPro-campanha-Windows na mesma pasta deste instalador.' }
$dest = Join-Path $edo 'EDOPro-campanha.exe'
if (Test-Path $dest) { Copy-Item $dest ($dest+'.bak-'+(Get-Date -Format yyyyMMdd-HHmmss)) }
Copy-Item $src $dest -Force
Write-Host "Motor instalado em $dest. EDOPro.exe original preservado."
