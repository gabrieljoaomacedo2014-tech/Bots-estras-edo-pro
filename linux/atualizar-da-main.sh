#!/usr/bin/env bash
# Traz as atualizações da main para a branch linux-version e deixa tudo pronto para Linux.
#
#   1. git fetch + merge da origin/main na branch atual (linux-version).
#   2. Se a main trouxer um .rar com a Campanha / hotfix do motor, extrai e copia o código
#      para EDO-Campanha/ e WindBot-Modular-2003/WindBot-v04/ (sem bin/obj).
#   3. Testa se as adaptações Linux ainda se aplicam (linux/adaptar_campanha.py).
#   4. Recompila o WindBot com Mono e, se achar o EDOPro, instala com backup.
#
# Não faz commit nem push: confira com "git status" / "git diff" e faça o commit você mesmo.
# Requisitos: git, unrar, rsync, python3, mono (xbuild).
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
cd "$ROOT"
WINDBOT_SRC="$ROOT/WindBot-Modular-2003/WindBot-v04"

for c in git unrar rsync python3 xbuild; do
    command -v "$c" >/dev/null || { echo "Falta '$c'. Instale: sudo apt install git unrar rsync python3 mono-complete"; exit 1; }
done
[ -d .git ] || { echo "Rode dentro de um clone do repositório (git clone ... -b linux-version)."; exit 1; }
if [ -n "$(git status --porcelain --untracked-files=no)" ]; then
    echo "Há alterações não commitadas. Faça commit ou 'git stash' antes de atualizar."; exit 1
fi

echo "== 1/4 Buscando a main"
git fetch origin
git merge --no-edit origin/main

echo "== 2/4 Procurando pacotes .rar da main"
# O .rar mais recente adicionado ao repositório (pela data do commit).
RAR=""
for f in $(git ls-files '*.rar'); do
    t=$(git log -1 --format=%ct -- "$f")
    if [ -z "$RAR" ] || [ "$t" -gt "$RAR_T" ]; then RAR="$f"; RAR_T="$t"; fi
done
if [ -n "$RAR" ]; then
    echo "Pacote: $RAR"
    TMP="$(mktemp -d)"; trap 'rm -rf "$TMP"' EXIT
    unrar x -y -idq "$RAR" "$TMP/"
    # Campanha: a pasta que contém Campanha/Campanha.csproj
    CAMP=$(find "$TMP" -path '*/Campanha/Campanha.csproj' -not -path '*/bin/*' | head -1)
    if [ -n "$CAMP" ]; then
        CAMP_ROOT="$(dirname "$(dirname "$CAMP")")"
        echo "  Campanha: $(basename "$CAMP_ROOT") -> EDO-Campanha/"
        rsync -a --exclude bin --exclude obj --exclude out-linux-wine "$CAMP_ROOT/" EDO-Campanha/
    fi
    # Hotfix do motor: pasta Fonte/ExecutorBase com o código do WindBot
    for EB in $(find "$TMP" -type d -path '*/Fonte/ExecutorBase' | sort); do
        echo "  Motor: $(echo "$EB" | sed "s|$TMP/||") -> WindBot-v04/ExecutorBase/"
        rsync -a --exclude bin --exclude obj "$EB/" "$WINDBOT_SRC/ExecutorBase/"
    done
else
    echo "Nenhum .rar encontrado (a main deve ter o código direto; o merge já trouxe)."
fi

echo "== 3/4 Testando as adaptações Linux"
python3 linux/adaptar_campanha.py EDO-Campanha/Campanha EDO-Campanha/out-linux-wine/fonte

echo "== 4/4 Compilando o WindBot (Mono)"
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
if [ -n "$EDOPRO_DIR" ]; then
    BK="$EDOPRO_DIR/WindBot.bak-$(date +%Y%m%d-%H%M%S)"
    cp -r "$EDOPRO_DIR/WindBot" "$BK"
    cp -r "$WINDBOT_SRC/bin/Release/." "$EDOPRO_DIR/WindBot/"
    echo "WindBot instalado em $EDOPRO_DIR/WindBot (backup: $BK)"
else
    echo "EDOPro não encontrado; defina EDOPRO_DIR=/caminho/EDOPro para instalar o WindBot."
fi

echo
echo "Pronto. Abra a Campanha com: ./EDO-Campanha/2_ABRIR_CAMPANHA.sh"
echo "Revise e salve no GitHub com: git status && git add -A && git commit && git push"
