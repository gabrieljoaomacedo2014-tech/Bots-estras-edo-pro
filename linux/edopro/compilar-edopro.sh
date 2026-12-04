#!/usr/bin/env bash
# Compila o EDOPro 41.0.2 com o "modo campanha" (linux/edopro/modo-campanha.patch) e instala
# como EDOPro-campanha na pasta do EDOPro. O EDOPro original não é alterado.
#
# O modo campanha é usado pelos botões "Quick Duel" e "Editar decks" da Campanha:
#   EDOPro-campanha -campaign arquivo.json
#   {"bot": "[2005] ...", "lflist": "...", "decks": [...], "resultFile": "...", "exitAfterDuel": true}
#   {"mode": "deckedit", "lflist": "Campanha - Minha Colecao"}
#
# Uso: ./linux/edopro/compilar-edopro.sh [pasta-do-código]   (padrão: ../edopro-src ao lado do repo)
# Baixa o código oficial (github.com/edo9300/edopro) e as dependências pré-compiladas do autor.
# Requisitos: git, curl, p7zip-full, build-essential (g++).
set -euo pipefail

VERSAO=41.0.2
AQUI="$(cd "$(dirname "$0")" && pwd)"
REPO="$(cd "$AQUI/../.." && pwd)"
FONTE="${1:-$REPO/../edopro-src}"
PATCH="$AQUI/modo-campanha.patch"

for c in git curl 7z g++ make; do
    command -v "$c" >/dev/null || { echo "Falta '$c'. Instale: sudo apt install git curl p7zip-full build-essential"; exit 1; }
done

if [ ! -d "$FONTE/.git" ]; then
    echo "== Baixando o código do EDOPro $VERSAO em $FONTE"
    git clone -q --depth 1 --branch "$VERSAO" --recurse-submodules --shallow-submodules \
        https://github.com/edo9300/edopro.git "$FONTE"
fi
cd "$FONTE"
if git rev-parse -q --verify refs/heads/campanha >/dev/null; then
    git switch -q campanha
else
    echo "== Aplicando o modo campanha"
    git switch -q -c campanha "$VERSAO"
    git apply "$PATCH"
    git add -A gframe
    git -c user.name=campanha -c user.email=campanha@localhost commit -q -m "Modo campanha (linux/edopro/modo-campanha.patch)"
fi

export TRAVIS_OS_NAME=linux TARGET_OS=linux ARCH=x64 BUILD_CONFIG=release PREMAKE_VERSION=5.0.0-beta1
export VCPKG_ROOT="$FONTE/vcpkg"
export VCPKG_CACHE_7Z_URL=https://github.com/edo9300/edopro-vcpkg-cache/releases/latest/download/installed_x64-linux.7z
[ -x premake5 ] || ./travis/install-premake5.sh
[ -d "$VCPKG_ROOT/installed" ] || ./travis/dependencies.sh
EDOPRO_DIR="${EDOPRO_DIR:-}"
if [ -z "$EDOPRO_DIR" ]; then
    for d in "$REPO/../EDOPro" "$HOME/ProjectIgnis" "$HOME/EDOPro"; do
        [ -f "$d/EDOPro" ] && { EDOPRO_DIR="$(cd "$d" && pwd)"; break; }
    done
fi

# Endereços padrão de download das imagens das cartas ("url": "default" no configs.json).
# No build oficial eles vêm de segredos do CI; aqui são lidos do EDOPro oficial instalado.
url_oficial(){ [ -n "$EDOPRO_DIR" ] && strings "$EDOPRO_DIR/EDOPro" 2>/dev/null | grep -m1 -E "$1" || true; }
BASE_IMG='https://pics.projectignis.org:2096'
PICS_URL="$(url_oficial '^https?://.*/pics/\{\}\.jpg$')"
FIELDS_URL="$(url_oficial '^https?://.*/field/\{\}\.png$')"
COVERS_URL="$(url_oficial '^https?://.*/pics/cover/\{\}\.jpg$')"
[ -n "$PICS_URL" ] || PICS_URL="$BASE_IMG/pics/{}.jpg"
[ -n "$FIELDS_URL" ] || FIELDS_URL="$BASE_IMG/field/{}.png"
[ -n "$COVERS_URL" ] || COVERS_URL="$BASE_IMG/pics/cover/{}.jpg"

echo "== Compilando (alguns minutos na primeira vez)"
./premake5 gmake2 --architecture=x64 --os=linux --bundled-font=NotoSansJP-Regular.otf --no-core=true \
    --vcpkg-root="$VCPKG_ROOT" --sound=sfml --no-joystick=true \
    --pics=\"$PICS_URL\" --fields=\"$FIELDS_URL\" --covers=\"$COVERS_URL\" \
    --discord=\"\" --update-url=\"\" >/dev/null
# Os endereços entram como #define: força recompilar quem os usa.
touch gframe/data_handler.cpp 2>/dev/null || true
make -C build -j"$(nproc)" config=release_x64 ygoprodll >/dev/null
if [ -z "$EDOPRO_DIR" ]; then
    echo "Compilado em $FONTE/bin/x64/release/ygoprodll. Copie para a pasta do EDOPro como EDOPro-campanha."
    exit 0
fi
if pgrep -x EDOPro-campanha >/dev/null; then echo "Feche o EDOPro-campanha e rode de novo."; exit 1; fi
cp "$FONTE/bin/x64/release/ygoprodll" "$EDOPRO_DIR/EDOPro-campanha"
echo "Instalado: $EDOPRO_DIR/EDOPro-campanha"
