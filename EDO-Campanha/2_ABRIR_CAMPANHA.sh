#!/usr/bin/env bash
# Equivalente Linux do 2_ABRIR_CAMPANHA.bat.
#
# A pasta Campanha/ fica igual à da main (versão Windows). Antes de compilar, este script
# copia o código para out-linux-wine/fonte e aplica as adaptações para Linux
# (linux/adaptar_campanha.py). Depois compila como app Windows autocontido e roda pelo Wine.
# Quando chegar uma versão nova da Campanha, basta substituir a pasta Campanha/ e rodar de novo.
#
# Argumentos extras são repassados à Campanha, ex.: ./2_ABRIR_CAMPANHA.sh --self-test-v07
# Pasta do EDOPro: detectada automaticamente, ou defina EDOPRO_DIR=/caminho/do/EDOPro.
set -euo pipefail

DIR="$(cd "$(dirname "$0")" && pwd)"
SRC="$DIR/Campanha"
ADAPTER="$DIR/../linux/adaptar_campanha.py"
OUT="$DIR/out-linux-wine"
EXE="$OUT/app/Campanha.exe"

command -v wine >/dev/null || { echo "Wine não encontrado. Instale com: sudo apt install wine"; exit 1; }
command -v dotnet >/dev/null || { echo ".NET SDK não encontrado. Instale com: sudo apt install dotnet-sdk-10.0"; exit 1; }
command -v python3 >/dev/null || { echo "python3 não encontrado. Instale com: sudo apt install python3"; exit 1; }
[ -f "$ADAPTER" ] || { echo "Adaptador não encontrado: $ADAPTER"; exit 1; }

# Recompila se o exe não existir ou se o código/adaptador for mais novo que ele.
if [ ! -f "$EXE" ] || [ -n "$(find "$SRC" "$ADAPTER" -maxdepth 1 \( -name '*.cs' -o -name '*.csproj' -o -name '*.py' \) -newer "$EXE")" ]; then
    echo "Adaptando a Campanha para Linux..."
    python3 "$ADAPTER" "$SRC" "$OUT/fonte"
    echo "Compilando Campanha para Windows (win-x64)..."
    dotnet publish "$OUT/fonte/Campanha.csproj" -c Release -r win-x64 --self-contained true \
        -p:EnableWindowsTargeting=true -o "$OUT/app"
    # A forja Legendary usa winsqlite3.dll (Windows 10/11), que o Wine não tem.
    # O e_sqlite3.dll tem a mesma API; com esse nome na pasta do app, ele é usado no lugar.
    [ -f "$OUT/app/e_sqlite3.dll" ] && cp "$OUT/app/e_sqlite3.dll" "$OUT/app/winsqlite3.dll"
fi

# Pasta do save: a Campanha (Wine) e o WindBot (Mono, nativo) precisam usar a mesma,
# porque o WindBot grava ali o pending.txt/.result dos duelos.
WINEPREFIX_DIR="${WINEPREFIX:-$HOME/.wine}"
WINE_SAVE="$WINEPREFIX_DIR/drive_c/users/$USER/AppData/Local/EDOProgression"
LINUX_SAVE="${XDG_DATA_HOME:-$HOME/.local/share}/EDOProgression"
mkdir -p "$WINE_SAVE" "$(dirname "$LINUX_SAVE")"
if [ ! -e "$LINUX_SAVE" ]; then
    ln -s "$WINE_SAVE" "$LINUX_SAVE"
elif [ ! -L "$LINUX_SAVE" ]; then
    echo "Aviso: $LINUX_SAVE já existe e não é link para o save do Wine; o WindBot pode não entregar resultados."
fi

# Porta do servidor local do EDOPro (para o monitor).
if [ -z "${EDOPRO_DIR:-}" ]; then
    for d in "$DIR/../../EDOPro" "$DIR/../EDOPro" "$HOME/ProjectIgnis" "$HOME/EDOPro"; do
        [ -d "$d/WindBot" ] && { EDOPRO_DIR="$d"; break; }
    done
fi
PORT=$(grep -iE '^\s*serverport\s*=' "${EDOPRO_DIR:-/nonexistent}/config/system.conf" 2>/dev/null | head -1 | sed 's/.*=\s*//' | tr -dc '0-9' || true)
PORT="${PORT:-7911}"

# Monitor de duelos: no lugar do Npcap, o tcpdump captura a interface loopback num .pcap
# que a Campanha lê (variável EDOCAMP_PCAP).
PCAP="$WINE_SAVE/monitor.pcap"
TCPDUMP_PID=""
if command -v tcpdump >/dev/null; then
    rm -f "$PCAP"
    # O AppArmor do Ubuntu proíbe o tcpdump de gravar em pastas ocultas (~/.wine) e de receber
    # sinais de outros processos. Por isso ele escreve no stdout e o "cat" grava o arquivo;
    # ao fechar, matamos o cat e o tcpdump sai sozinho (SIGPIPE) no próximo pacote.
    tcpdump -i lo -U -s 0 -w - "tcp port $PORT" 2>/dev/null | cat > "$PCAP" &
    TCPDUMP_PID=$!   # PID do cat (último comando do pipe)
    sleep 1
    # Um pacote de teste na porta força o tcpdump a gravar o cabeçalho do .pcap.
    (exec 3<>/dev/tcp/127.0.0.1/"$PORT") 2>/dev/null || true; sleep 0.5
    if [ -s "$PCAP" ]; then
        export EDOCAMP_PCAP="$(winepath -w "$PCAP" 2>/dev/null)"
        parar_captura(){ kill "$TCPDUMP_PID" 2>/dev/null; sleep 0.3; (exec 3<>/dev/tcp/127.0.0.1/"$PORT") 2>/dev/null || true; }
        trap parar_captura EXIT
        trap 'exit 130' INT TERM HUP   # fechar o terminal/Ctrl+C também encerra a captura
    else
        echo "tcpdump sem permissão de captura. Rode uma vez:"
        echo "  sudo setcap cap_net_raw,cap_net_admin=eip $(command -v tcpdump)"
        kill "$TCPDUMP_PID" 2>/dev/null || true
    fi
else
    echo "tcpdump não instalado (sudo apt install tcpdump); monitor de duelos desativado."
fi

# A Campanha lê economia.json, produtos.json etc. do diretório atual: usamos a pasta
# original, assim as configurações editadas no app continuam valendo entre builds.
cd "$SRC"
WINEDEBUG="${WINEDEBUG:--all}" wine "$EXE" "$@"
