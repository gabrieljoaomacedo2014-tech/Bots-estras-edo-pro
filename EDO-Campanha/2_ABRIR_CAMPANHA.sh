#!/usr/bin/env bash
# Equivalente Linux do 2_ABRIR_CAMPANHA.bat.
#
# A pasta Campanha/ fica igual à da main (versão Windows). Antes de compilar, este script
# copia o código para out-linux-wine/fonte e aplica as adaptações para Linux
# (linux/adaptar_campanha.py). Depois compila como app Windows autocontido e roda pelo Wine.
# Quando chegar uma versão nova da Campanha, basta substituir a pasta Campanha/ e rodar de novo.
#
# Argumentos extras são repassados à Campanha, ex.: ./2_ABRIR_CAMPANHA.sh --self-test-v09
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
if [ ! -f "$EXE" ] || [ -n "$(find "$SRC" "$ADAPTER" "$(dirname "$ADAPTER")/campanha" -maxdepth 1 \( -name '*.cs' -o -name '*.csproj' -o -name '*.py' \) -newer "$EXE")" ]; then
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

# Portas monitoradas: a do servidor do EDOPro (system.conf), a escolhida em "Rede / equipe"
# (Campanha/monitor.json, v0.9) e a padrão 7911.
if [ -z "${EDOPRO_DIR:-}" ]; then
    for d in "$DIR/../../EDOPro" "$DIR/../EDOPro" "$HOME/ProjectIgnis" "$HOME/EDOPro"; do
        [ -d "$d/WindBot" ] && { EDOPRO_DIR="$d"; break; }
    done
fi
PORTS="7911"
P=$(grep -iE '^\s*serverport\s*=' "${EDOPRO_DIR:-/nonexistent}/config/system.conf" 2>/dev/null | head -1 | sed 's/.*=\s*//' | tr -dc '0-9' || true)
[ -n "$P" ] && PORTS="$PORTS $P"
P=$(python3 -c 'import json,sys;print(int(json.load(open(sys.argv[1],encoding="utf-8-sig"))["Port"]))' "$SRC/monitor.json" 2>/dev/null || true)
[ -n "$P" ] && PORTS="$PORTS $P"
PORTS="$(tr ' ' '\n' <<<"$PORTS" | sort -un | tr '\n' ' ')"; PORTS="${PORTS% }"
FILTRO="tcp and ($(sed 's/\([0-9]\+\)/port \1/g; s/ port/ or port/g' <<<"$PORTS"))"
PROBE_PORT="${PORTS%% *}"

# Monitor de duelos: no lugar do Npcap, o tcpdump captura todas as interfaces (loopback para
# duelos locais, LAN/ZeroTier para duelos em grupo) num .pcap que a Campanha lê (EDOCAMP_PCAP).
PCAP="$WINE_SAVE/monitor.pcap"
TCPDUMP_PID=""; VIGIA_PID=""

# O Wine não enxerga processos Linux (EDOPro, EDOPro-campanha): a lista dos nomes vai para
# EDOCAMP_PROCS a cada segundo (música pausa com o EDOPro aberto, "EDOPro já aberto" etc.).
PROCS="$WINE_SAVE/processos.txt"
(   trap 'exit 0' TERM
    while :; do
        ps -eo args= 2>/dev/null | awk '{n=$1; sub(".*/","",n); print n}' | sort -u > "$PROCS.tmp"
        mv -f "$PROCS.tmp" "$PROCS"
        sleep 1
    done ) &
PROCS_PID=$!
export EDOCAMP_PROCS="$(winepath -w "$PROCS" 2>/dev/null)"
trap 'kill "$PROCS_PID" 2>/dev/null' EXIT
trap 'exit 130' INT TERM HUP
if command -v tcpdump >/dev/null; then
    rm -f "$PCAP"
    # O AppArmor do Ubuntu proíbe o tcpdump de gravar em pastas ocultas (~/.wine) e de receber
    # sinais de outros processos. Por isso ele escreve no stdout e o "cat" grava o arquivo;
    # ao fechar, matamos o cat e o tcpdump sai sozinho (SIGPIPE) no próximo pacote.
    tcpdump -i any -U -s 0 -w - "$FILTRO" 2>/dev/null | cat > "$PCAP" &
    TCPDUMP_PID=$!   # PID do cat (último comando do pipe)
    sleep 1
    # Um pacote de teste na porta força o tcpdump a gravar o cabeçalho do .pcap.
    (exec 3<>/dev/tcp/127.0.0.1/"$PROBE_PORT") 2>/dev/null || true; sleep 0.5
    if [ -s "$PCAP" ]; then
        export EDOCAMP_PCAP="$(winepath -w "$PCAP" 2>/dev/null)"
        export EDOCAMP_PORTS="$PORTS"
        export EDOCAMP_LOCAL_IPS="$(hostname -I 2>/dev/null || true)"
        # Duelos em grupo (v0.9): o anfitrião só aceita como bot uma conexão aberta por um
        # processo WindBot.exe. No Linux o WindBot roda no Mono, fora do Wine, então a lista
        # dessas conexões é gerada aqui (ss) a cada segundo.
        if command -v ss >/dev/null; then
            BOTS="$WINE_SAVE/windbots.txt"
            (   trap 'exit 0' TERM
                while :; do
                    ss -tnpH state established 2>/dev/null | while read -r _ _ local peer proc; do
                        for pid in $(grep -o 'pid=[0-9]*' <<<"$proc" | cut -d= -f2); do
                            if tr '\0' '\n' < "/proc/$pid/cmdline" 2>/dev/null | grep -qiE '(^|[/\\])WindBot\.exe$'; then
                                echo "$local $peer"; break
                            fi
                        done
                    done > "$BOTS.tmp"
                    mv -f "$BOTS.tmp" "$BOTS"
                    sleep 1
                done ) &
            VIGIA_PID=$!
            export EDOCAMP_WINDBOTS="$(winepath -w "$BOTS" 2>/dev/null)"
        fi
        parar_captura(){
            kill "$PROCS_PID" 2>/dev/null
            [ -n "$VIGIA_PID" ] && kill "$VIGIA_PID" 2>/dev/null
            kill "$TCPDUMP_PID" 2>/dev/null; sleep 0.3
            (exec 3<>/dev/tcp/127.0.0.1/"$PROBE_PORT") 2>/dev/null || true
        }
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
