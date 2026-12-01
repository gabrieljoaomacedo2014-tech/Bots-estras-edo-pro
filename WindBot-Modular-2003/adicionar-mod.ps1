$ErrorActionPreference='Stop'
$path=Read-Host 'Pasta do EDOPro (Enter = C:\ProjectIgnis)'
if ([string]::IsNullOrWhiteSpace($path)) {$path='C:\ProjectIgnis'}
$target=Join-Path ($path.Trim('"')) 'WindBot'
if (Get-Process -Name WindBot,EDOPro,ygopro -ErrorAction SilentlyContinue) { throw 'Feche o EDOPro e o WindBot.' }
$p=(Read-Host 'Caminho do perfil JSON do novo bot').Trim('"')
$d=(Read-Host 'Caminho do deck YDK do novo bot').Trim('"')
$profile=Get-Content -LiteralPath $p -Raw -Encoding UTF8 | ConvertFrom-Json
$id=[string]$profile.Id
if($id -notmatch '^CMP_[A-Za-z0-9_]+$' -or [string]::IsNullOrWhiteSpace($profile.Name) -or [string]::IsNullOrWhiteSpace($profile.Strategy)) {throw 'Perfil invalido; veja um exemplo em CampaignProfiles.'}
$main=@();$extra=@();$side=@();$zone=0
foreach($line in Get-Content -LiteralPath $d) {
 $l=$line.Trim(); if($l -eq '#main'){$zone=0} elseif($l -eq '#extra'){$zone=1} elseif($l -eq '!side'){$zone=2} elseif($l -match '^\d+$'){if($zone -eq 0){$main+=$l} elseif($zone -eq 1){$extra+=$l} else{$side+=$l}}
}
if($main.Count -lt 20 -or $main.Count -gt 60 -or $extra.Count -gt 15 -or $side.Count -gt 15 -or @(($main+$extra+$side)|Group-Object|Where-Object Count -gt 3).Count -gt 0){throw 'Deck fora dos limites de quantidade.'}
$bfile=Join-Path $target 'bots.json'; $parsedBots=Get-Content -LiteralPath $bfile -Raw -Encoding UTF8|ConvertFrom-Json; $bots=@($parsedBots)
if($bots|Where-Object {$_.deck -eq $id}){throw 'ID ja cadastrado; escolha outro ID para um novo rival.'}
$pd=Join-Path $target 'CampaignProfiles'; if(!(Test-Path $pd)){throw 'Instale primeiro a versao modular.'}
$dp=Join-Path $target "Decks\$id.ydk"; $pp=Join-Path $pd "$id.json"
if((Test-Path $dp) -or (Test-Path $pp)){throw 'Ja existem arquivos com esse ID.'}
Copy-Item -LiteralPath $bfile -Destination ($bfile+'.pre_'+(Get-Date -Format 'yyyyMMdd_HHmmss')+'.bak')
Copy-Item -LiteralPath $d -Destination $dp
Copy-Item -LiteralPath $p -Destination $pp
$bots+=@([pscustomobject]@{name=$profile.Name;deck=$id;difficulty=[int]$profile.Difficulty;masterRules=@(3,4,5)})
[IO.File]::WriteAllText($bfile,(ConvertTo-Json -InputObject @($bots) -Depth 20),(New-Object System.Text.UTF8Encoding($false)))
Write-Host 'Novo duelista registrado. Reinicie o EDOPro.' -ForegroundColor Green
