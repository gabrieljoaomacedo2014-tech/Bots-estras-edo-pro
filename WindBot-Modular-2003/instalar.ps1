$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$release = Join-Path $root 'WindBot-v04\bin\Release'
$source = Join-Path $root 'WindBot-v04'
$default = 'C:\ProjectIgnis'
$path = Read-Host "Pasta do EDOPro (Enter = $default)"
if ([string]::IsNullOrWhiteSpace($path)) { $path = $default }
$path = $path.Trim('"')
$target = Join-Path $path 'WindBot'
if (!(Test-Path (Join-Path $target 'WindBot.exe')) -or !(Test-Path (Join-Path $target 'bots.json'))) { throw 'Pasta WindBot instalada nao encontrada.' }
if (Get-Process -Name WindBot,EDOPro,ygopro -ErrorAction SilentlyContinue) { throw 'Feche EDOPro e WindBot antes de instalar.' }
foreach ($f in @('WindBot.exe','ExecutorBase.dll')) { if (!(Test-Path (Join-Path $release $f))) { throw 'Compile antes de instalar.' } }
$old = Get-Content (Join-Path $target 'bots.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$new = Get-Content (Join-Path $root 'bots-2003.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$stock = Get-Content (Join-Path $source 'bots.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$toon = @($stock | Where-Object { $_.deck -eq 'ToonLucky' })
$merged = @($old)
# Iterate each JSON record, not an array wrapped by ConvertFrom-Json.
foreach ($entry in (@($toon) + @($new))) {
    if (!($merged | Where-Object { $_.deck -eq $entry.deck })) { $merged += $entry }
}
# Check all files before making changes to the installation.
foreach ($entry in $new) {
    $id = $entry.deck
    if ($id -isnot [string] -or $id -notmatch '^CMP_[A-Za-z0-9_]+$') { throw 'ID de bot invalido.' }
    foreach ($relative in @("CampaignProfiles\$id.json", "Decks\$id.ydk")) {
        if (!(Test-Path -LiteralPath (Join-Path $source $relative) -PathType Leaf)) { throw "Arquivo ausente: $relative" }
    }
}
if (!(Test-Path -LiteralPath (Join-Path $source 'Decks\AI_ToonLucky.ydk') -PathType Leaf)) { throw 'Deck Toon ausente na origem.' }
Write-Host "Perfis verificados: $(@($new).Count)"
$backup = Join-Path $path ('WindBot_backup_pre_Campanha_' + (Get-Date -Format 'yyyyMMdd_HHmmss'))
Copy-Item -LiteralPath $target -Destination $backup -Recurse
Write-Host "Backup: $backup"
try {
    foreach ($f in @('WindBot.exe','ExecutorBase.dll','ExecutorBase.pdb','WindBot.exe.config','Mono.Data.Sqlite.dll','sqlite3.dll')) { $p=Join-Path $release $f; if(Test-Path $p) { Copy-Item -LiteralPath $p -Destination (Join-Path $target $f) -Force } }
    $profiles=Join-Path $target 'CampaignProfiles'; $decks=Join-Path $target 'Decks'; New-Item -ItemType Directory -Path $profiles,$decks -Force | Out-Null
    foreach ($entry in $new) {
        $id=[string]$entry.deck
        Write-Host "Instalando perfil: $id"
        $p=Join-Path $source "CampaignProfiles\$id.json"; $d=Join-Path $source "Decks\$id.ydk"
        if (!(Test-Path (Join-Path $profiles "$id.json"))) { Copy-Item -LiteralPath $p -Destination $profiles }
        if (!(Test-Path (Join-Path $decks "$id.ydk"))) { Copy-Item -LiteralPath $d -Destination $decks }
    }
    if (!(Test-Path (Join-Path $decks 'AI_ToonLucky.ydk'))) { Copy-Item (Join-Path $source 'Decks\AI_ToonLucky.ydk') -Destination $decks }
    $json=ConvertTo-Json -InputObject @($merged) -Depth 20
    [IO.File]::WriteAllText((Join-Path $target 'bots.json'),$json,(New-Object System.Text.UTF8Encoding($false)))
    Write-Host 'Instalado. 15 bots de 2003 adicionados. Os registros de bots anteriores foram mantidos.' -ForegroundColor Green
} catch {
    Write-Warning "Falha na instalacao. Restaurando backup: $backup"
    Copy-Item -Path (Join-Path $backup '*') -Destination $target -Recurse -Force
    throw
}
