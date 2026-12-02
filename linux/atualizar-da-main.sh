#!/usr/bin/env bash
# Traz as atualizações da main para a branch linux-version e deixa tudo pronto para Linux.
#
# A main tem o jogo atualizado (código Windows normal, sem .rar). Este script só acrescenta
# o suporte Linux:
#   1. git fetch + merge da origin/main na branch atual (linux-version). Se o merge trouxer um
#      patch .zip da Campanha (ex.: EDO-Campanha-v09-...-PATCH.zip, com a pasta Campanha/
#      dentro), ele é extraído sobre EDO-Campanha/ como o LEIA-ME do patch manda fazer.
#   2. Confere se as adaptações Linux da Campanha ainda se aplicam (linux/adaptar_campanha.py).
#      A Campanha em si é adaptada e compilada pelo EDO-Campanha/2_ABRIR_CAMPANHA.sh.
#   3. Recompila o WindBot com Mono e instala no EDOPro (com backup), preservando os bots
#      já instalados: bots.json é MESCLADO e decks/perfis existentes não são sobrescritos.
#   4. Instala pacotes de bots presentes no repositório (pastas com duelistas-ANO.json),
#      pelo linux/instalar_bots.py. Bots já instalados iguais são mantidos.
#
# Não faz commit nem push: confira com "git status" / "git diff" e faça o commit você mesmo.
# Requisitos: git, python3, mono (xbuild).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
WINDBOT_SRC="$ROOT/WindBot-Modular-2003/WindBot-v04"

for c in git python3 xbuild unzip; do
    command -v "$c" >/dev/null || { echo "Falta '$c'. Instale: sudo apt install git python3 mono-complete unzip"; exit 1; }
done
[ -d .git ] || { echo "Rode dentro de um clone do repositório (git clone ... -b linux-version)."; exit 1; }
echo "== 1/4 Trazendo a main"
git fetch origin
# Alterações locais (ex.: economia.json editado no app) são guardadas e reaplicadas depois.
GUARDOU=0
if [ -n "$(git status --porcelain --untracked-files=no)" ]; then
    echo "Guardando alterações locais:"; git status --short --untracked-files=no
    git stash push -q -m "atualizar-da-main $(date +%F_%T)" && GUARDOU=1
fi
ANTES="$(git rev-parse HEAD)"
if ! git merge --no-edit origin/main; then
    # O código do jogo nesta branch deve ser igual ao da main (o suporte Linux fica em linux/,
    # no 2_ABRIR_CAMPANHA.sh e no .gitignore). Conflitos fora disso: vale a versão da main.
    PROPRIOS='^(linux/|EDO-Campanha/2_ABRIR_CAMPANHA\.sh$|\.gitignore$)'
    while IFS= read -r f; do
        if ! grep -qE "$PROPRIOS" <<<"$f"; then
            if git checkout --theirs -- "$f" 2>/dev/null; then git add -- "$f"; else git rm -q -- "$f"; fi
            echo "  conflito resolvido com a versão da main: $f"
        fi
    done < <(git diff --name-only --diff-filter=U)
    if [ -n "$(git diff --name-only --diff-filter=U)" ] || ! git commit -q --no-edit; then
        echo "Conflito no merge com a main em arquivos do suporte Linux:"; git diff --name-only --diff-filter=U
        echo "Resolva os arquivos marcados e rode 'git commit'."
        [ "$GUARDOU" = 1 ] && echo "Suas alterações locais estão guardadas: recupere com 'git stash pop'."
        exit 1
    fi
fi
if [ "$GUARDOU" = 1 ] && ! git stash pop -q; then
    echo "A main mudou os mesmos arquivos que você alterou localmente (veja 'git status')."
    echo "Resolva os conflitos; sua versão continua guardada em 'git stash list'."
    exit 1
fi

# Patches da Campanha enviados como .zip na main: aplica sobre EDO-Campanha/.
while IFS= read -r z; do
    case "$z" in *.zip|*.ZIP) ;; *) continue ;; esac
    if unzip -Z1 "$z" 2>/dev/null | grep -q '^Campanha/'; then
        unzip -o -q "$z" -d EDO-Campanha && echo "Patch aplicado em EDO-Campanha/: $z"
    else
        echo "Aviso: $z não tem a pasta Campanha/; extraia manualmente se for preciso."
    fi
done < <(git diff --name-only --diff-filter=A "$ANTES" HEAD)

echo "== 2/4 Conferindo as adaptações Linux da Campanha"
python3 linux/adaptar_campanha.py EDO-Campanha/Campanha EDO-Campanha/out-linux-wine/fonte

echo "== 3/4 Compilando o WindBot (Mono)"
LOG="$(cd "$WINDBOT_SRC" && xbuild /p:Configuration=Release /p:TargetFrameworkVersion=v4.5 WindBot.csproj 2>&1 || true)"
if ! grep -q " 0 Error(s)" <<<"$LOG"; then
    grep -E "error" <<<"$LOG" | head -20
    echo "Falha ao compilar o WindBot. Nada foi instalado no EDOPro."; exit 1
fi
EDOPRO_DIR="${EDOPRO_DIR:-}"
if [ -z "$EDOPRO_DIR" ]; then
    for d in "$ROOT/../EDOPro" "$HOME/ProjectIgnis" "$HOME/EDOPro"; do
        [ -d "$d/WindBot" ] && { EDOPRO_DIR="$(cd "$d" && pwd)"; break; }
    done
fi
if [ -z "$EDOPRO_DIR" ]; then
    echo "EDOPro não encontrado; defina EDOPRO_DIR=/caminho/EDOPro para instalar."; exit 0
fi
if pgrep -x EDOPro >/dev/null; then echo "Feche o EDOPro e rode de novo."; exit 1; fi
DEST="$EDOPRO_DIR/WindBot"
BK="$EDOPRO_DIR/WindBot.bak-$(date +%Y%m%d-%H%M%S)"
cp -r "$DEST" "$BK"
NEW="$WINDBOT_SRC/bin/Release"
# Binários e configurações do programa: substitui.
find "$NEW" -maxdepth 1 -type f ! -name bots.json -exec cp {} "$DEST/" \;
# Decks, perfis e falas: só acrescenta o que falta (não apaga nem troca o que você instalou).
for sub in Decks CampaignProfiles Dialogs; do
    [ -d "$NEW/$sub" ] && cp -r --update=none "$NEW/$sub/." "$DEST/$sub/"
done
# bots.json: acrescenta registros novos do repositório, mantendo os já instalados.
python3 - "$NEW/bots.json" "$DEST/bots.json" <<'EOF'
import json, sys
novo, atual = (json.load(open(p, encoding="utf-8-sig")) for p in sys.argv[1:3])
decks = {b["deck"] for b in atual}
add = [b for b in novo if b["deck"] not in decks]
json.dump(atual + add, open(sys.argv[2], "w", encoding="utf-8"), ensure_ascii=False, indent=4)
print(f"bots.json: {len(atual)} mantidos, {len(add)} novos do repositório")
EOF
echo "WindBot instalado em $DEST (backup: $BK)"

echo "== 4/4 Pacotes de bots no repositório"
achou=0
while IFS= read -r m; do
    achou=1
    python3 linux/instalar_bots.py "$(dirname "$m")" --edopro "$EDOPRO_DIR" -s || echo "  (pacote $(dirname "$m") não instalado; veja o erro acima)"
done < <(git ls-files '*duelistas-*.json')
[ "$achou" = 1 ] || echo "Nenhum pacote duelistas-ANO.json no repositório."

echo
echo "Pronto. Abra a Campanha com: ./EDO-Campanha/2_ABRIR_CAMPANHA.sh"
echo "Revise e salve no GitHub com: git status && git add -A && git commit && git push"
