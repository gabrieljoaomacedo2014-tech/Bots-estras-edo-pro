#!/usr/bin/env bash
# Equivalente Linux do 2_ABRIR_CAMPANHA.bat.
# Compila a Campanha (Windows Forms) como app Windows autocontido e roda pelo Wine.
# Limitações no Wine: o monitor de duelos (Npcap) e o botão "abrir EDOPro" não funcionam.
set -euo pipefail

DIR="$(cd "$(dirname "$0")" && pwd)"
SRC="$DIR/Campanha"
OUT="$DIR/out-linux-wine"
EXE="$OUT/Campanha.exe"

command -v wine >/dev/null || { echo "Wine não encontrado. Instale com: sudo apt install wine"; exit 1; }
command -v dotnet >/dev/null || { echo ".NET SDK não encontrado. Instale com: sudo apt install dotnet-sdk-10.0"; exit 1; }

# Recompila se o exe não existir ou se algum fonte for mais novo que ele.
if [ ! -f "$EXE" ] || [ -n "$(find "$SRC" -maxdepth 1 \( -name '*.cs' -o -name '*.csproj' \) -newer "$EXE")" ]; then
    echo "Compilando Campanha para Windows (win-x64)..."
    dotnet publish "$SRC/Campanha.csproj" -c Release -r win-x64 --self-contained true \
        -p:EnableWindowsTargeting=true -o "$OUT"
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

# Monitor de duelos: no lugar do Npcap, o tcpdump captura a interface loopback num .pcap
# que a Campanha lê (variável EDOCAMP_PCAP).
EDO_CONF="$DIR/../../EDOPro/config/system.conf"
PORT=$(grep -iE '^\s*serverport\s*=' "$EDO_CONF" 2>/dev/null | head -1 | sed 's/.*=\s*//' | tr -dc '0-9')
PORT="${PORT:-7911}"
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
        kill "$TCPDUMP_PID" 2>/dev/null
    fi
else
    echo "tcpdump não instalado (sudo apt install tcpdump); monitor de duelos desativado."
fi

# A Campanha procura economia.json/produtos.json no diretório atual.
cd "$SRC"
WINEDEBUG="${WINEDEBUG:--all}" wine "$EXE" "$@"
