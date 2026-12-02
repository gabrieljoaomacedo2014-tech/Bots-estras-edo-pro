# Reconstroi os arquivos-fonte a partir dos dois arquivos publicados no repositorio.
# Execute a partir de um clone Git. Nao acessa saves, AppData, nem a instalacao do EDOPro.
param([switch]$Verificar)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (Test-Path -LiteralPath (Join-Path $root 'EDO-Campanha/Campanha/DashboardV010.cs')) { throw 'A v0.1.0 ja esta instalada; o sincronizador v0.9 nao pode sobrescreve-la.' }
$rar = Join-Path $root 'EDO-Campanha-v07-Legendary-COMPLETO.rar'
$zip = Join-Path $root 'EDO-Campanha-v09-Duelos-em-Grupo-PATCH.zip'
if (!(Test-Path -LiteralPath $rar) -or !(Test-Path -LiteralPath $zip)) { throw 'Arquivos de origem ausentes.' }
$seven = Get-Command 7z.exe -ErrorAction SilentlyContinue
$sevenPath = if ($seven) { $seven.Source } else { Join-Path $env:ProgramFiles '7-Zip\7z.exe' }
if (!(Test-Path -LiteralPath $sevenPath)) { throw 'Instale o 7-Zip antes de continuar.' }
$tmp = Join-Path ([System.IO.Path]::GetTempPath()) ('edo-sync-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tmp | Out-Null
function Copy-Source([string]$source,[string]$target) {
    if (!(Test-Path -LiteralPath $source -PathType Container)) { throw "Pasta ausente: $source" }
    $src = (Resolve-Path -LiteralPath $source).Path
    foreach ($f in Get-ChildItem -LiteralPath $src -File -Recurse) {
        $rel = $f.FullName.Substring($src.Length + 1)
        if ($rel -match '(^|[\\/])(bin|obj|out|\.git|\.vs)([\\/]|$)') { continue }
        if ($f.Name -match '^(save([.\-]|$)|monitor\.json|pending\.txt|resultado-teste|\.env)') { continue }
        if ($f.Extension -notin @('.cs','.csproj','.json','.bat','.ps1','.txt','.md','.html','.jpg','.jpeg','.png','.webp','.cdb','.diff','.dll') -and $f.Name -notin @('COPYING','LICENSE')) { continue }
        if ($f.Extension -eq '.cdb' -and $f.Name -ne 'fixture.cdb') { continue }
        if ($f.Extension -eq '.dll' -and $f.Name -ne 'Mono.Data.Sqlite.dll') { continue }
        if ($f.Extension -eq '.json' -and $f.Name -notin @('catalogo-correcoes.json','economia.json','historical_shop.json','legendary_cards.json','produtos.json','raridades.json','starter.json','fontes.json','fontes-v082.json')) { continue }
        $dest = Join-Path $target $rel
        New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
        Copy-Item -LiteralPath $f.FullName -Destination $dest -Force
    }
}
try {
    $base = Join-Path $tmp 'base'
    $patch = Join-Path $tmp 'patch'
    & $sevenPath x '-y' "-o$base" $rar
    if ($LASTEXITCODE -ne 0) { throw 'Falha ao extrair o RAR.' }
    Expand-Archive -LiteralPath $zip -DestinationPath $patch
    $archiveRoot = Join-Path $base 'EDO-Campanha-v07-Legendary-COMPLETO'
    $staged = Join-Path $tmp 'campanha'
    Copy-Source (Join-Path $archiveRoot 'EDO-Campanha') $staged
    Copy-Source $patch $staged
    $app = Join-Path $staged 'Campanha'
    foreach ($name in @('Campanha.csproj','Program.cs','LocalDuelMonitor.cs','GroupV09.cs','ShopV06.cs','LegendaryV07.cs','HistoricalV08.cs','PhotoV082.cs','TestesV06.cs','TestesV07.cs','TestesV08.cs','economia.json','legendary_cards.json','historical_shop.json','raridades.json','imagens-produtos/fontes-v082.json','imagens-produtos/campanha-0.jpg','imagens-produtos/campanha-1.jpg','imagens-produtos/campanha-2.jpg','imagens-produtos/campanha-3.jpg')) {
        if (!(Test-Path -LiteralPath (Join-Path $app $name) -PathType Leaf)) { throw "Dependencia ausente: $name" }
    }
    $leg = Get-Content -LiteralPath (Join-Path $app 'legendary_cards.json') -Raw | ConvertFrom-Json
    foreach ($id in @(511600398,511600399,511600400)) {
        if (@($leg | Where-Object { $_.id -eq $id -and $_.craftCost -eq 300 }).Count -ne 1) { throw "Custo lendario incorreto: $id" }
    }
    if ($Verificar) {
        Push-Location $app
        try {
            dotnet build Campanha.csproj -c Release
            if ($LASTEXITCODE -ne 0) { throw 'Build falhou; nao copiando a versao para o repositorio.' }
            dotnet run --no-build --project Campanha.csproj -c Release -- --self-test-v09
            if ($LASTEXITCODE -ne 0 -or !(Test-Path 'resultado-teste-v09.txt')) { throw 'Autoteste falhou.' }
            Get-Content 'resultado-teste-v09.txt'
        } finally { Pop-Location }
    }
    Copy-Source $staged (Join-Path $root 'EDO-Campanha')
    $motor = Join-Path $archiveRoot 'EDO-Motor-Universal-Hotfix-v01'
    if (Test-Path -LiteralPath $motor) { Copy-Source $motor (Join-Path $root 'EDO-Motor-Universal-Hotfix-v01') }
    Write-Host 'Fontes copiadas. Revise git status antes de publicar. Nenhum save foi acessado.'
} finally {
    Remove-Item -LiteralPath $tmp -Recurse -Force
}
