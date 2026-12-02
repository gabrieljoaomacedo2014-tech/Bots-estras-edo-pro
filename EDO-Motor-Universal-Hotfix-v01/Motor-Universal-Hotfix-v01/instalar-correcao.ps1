$ErrorActionPreference = 'Stop'
$path=Read-Host 'Pasta do EDOPro (Enter = C:\ProjectIgnis)'
if([string]::IsNullOrWhiteSpace($path)){$path='C:\ProjectIgnis'}
$path=$path.Trim('"')
$target=Join-Path $path 'WindBot'
$dll=Join-Path $target 'ExecutorBase.dll'
if (!(Test-Path -LiteralPath $dll -PathType Leaf) -or !(Test-Path -LiteralPath (Join-Path $target 'WindBot.exe') -PathType Leaf)) {throw 'WindBot instalado nao encontrado.'}
if (!(Test-Path -LiteralPath (Join-Path $target 'CampaignProfiles') -PathType Container)) {throw 'Instale primeiro o WindBot Modular v0.5.2.'}
if (Get-Process -Name WindBot,EDOPro,ygopro -ErrorAction SilentlyContinue) {throw 'Feche o EDOPro e o WindBot antes de continuar.'}
if (!(Get-Command dotnet -ErrorAction SilentlyContinue)) {throw 'SDK .NET nao encontrado.'}
$proj=Join-Path $PSScriptRoot 'Fonte\ExecutorBase\ExecutorBase.csproj'
Write-Host 'Compilando somente a biblioteca de IA. Aguarde a conclusao do comando.'
& dotnet build $proj -c Release '-p:TargetFrameworkVersion=v4.8'
if ($LASTEXITCODE -ne 0) {throw 'Falha na compilacao. Nenhum arquivo do EDOPro alterado.'}
$new=Join-Path $PSScriptRoot 'Fonte\ExecutorBase\bin\Release\ExecutorBase.dll'
if (!(Test-Path -LiteralPath $new -PathType Leaf)) {throw 'DLL compilada nao encontrada. Nenhum arquivo alterado.'}
if ([Reflection.AssemblyName]::GetAssemblyName($new).FullName -ne [Reflection.AssemblyName]::GetAssemblyName($dll).FullName) {throw 'Identidade da DLL diferente. Nenhum arquivo alterado.'}
if (Get-Process -Name WindBot,EDOPro,ygopro -ErrorAction SilentlyContinue) {throw 'Feche o jogo antes de aplicar a DLL.'}
$backup=$dll+'.pre-universal-'+(Get-Date -Format 'yyyyMMdd_HHmmss_fff')+'.bak'
Copy-Item -LiteralPath $dll -Destination $backup
try {
    Copy-Item -LiteralPath $new -Destination $dll -Force
    if ((Get-FileHash -LiteralPath $new).Hash -ne (Get-FileHash -LiteralPath $dll).Hash) {throw 'Verificacao da DLL falhou.'}
} catch {
    Copy-Item -LiteralPath $backup -Destination $dll -Force
    throw
}
Write-Host 'HOTFIX UNIVERSAL INSTALADO. Decks, perfis, recompensas e saves preservados.' -ForegroundColor Green
Write-Host "Backup: $backup"
Write-Host 'Abra o EDOPro novamente e teste Chaos Control e os outros bots modulares.'
