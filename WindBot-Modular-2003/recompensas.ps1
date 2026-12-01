$ErrorActionPreference='Stop'
$p=(Read-Host 'Cole o caminho completo de economia.json da campanha v0.5 (feche a campanha antes)').Trim('"')
if (!(Test-Path -LiteralPath $p -PathType Leaf) -or (Split-Path $p -Leaf) -ne 'economia.json') { throw 'Arquivo economia.json nao encontrado.' }
$e=Get-Content -LiteralPath $p -Raw -Encoding UTF8 | ConvertFrom-Json
if ($null -eq $e.Stages -or $null -eq $e.DefaultWin) { throw 'Arquivo nao parece ser a configuracao da campanha.' }
$rules=@($e.BotRewards | Where-Object { $null -ne $_ })
$incoming = Get-Content (Join-Path $PSScriptRoot 'recompensas-2003.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach($r in $incoming) {
    if (!($rules | Where-Object { $_.Engine -eq $r.Engine -and [string]::IsNullOrWhiteSpace($_.DeckHash) })) { $rules += $r }
}
$e | Add-Member -MemberType NoteProperty -Name BotRewards -Value @($rules) -Force
Copy-Item -LiteralPath $p -Destination ($p+'.pre2003_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'.bak')
[IO.File]::WriteAllText($p,(ConvertTo-Json -InputObject $e -Depth 50),(New-Object System.Text.UTF8Encoding($false)))
Write-Host 'Recompensas incluidas. Configuracoes anteriores preservadas.' -ForegroundColor Green
