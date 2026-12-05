# EDO Campanha no Linux

A Campanha é um app Windows Forms. No Linux ela é compilada como app Windows e roda pelo
**Wine**. O WindBot roda direto com **Mono**, chamado pelo EDOPro Linux.

## Instalação (uma vez)

```bash
sudo apt install wine dotnet-sdk-10.0 mono-complete python3 tcpdump unrar unzip git
sudo setcap cap_net_raw,cap_net_admin=eip /usr/bin/tcpdump   # monitor de duelos sem sudo
git clone -b linux-version https://github.com/gabrieljoaomacedo2014-tech/Bots-estras-edo-pro.git
```

## Uso

| Windows (.bat)              | Linux                                               |
|-----------------------------|-----------------------------------------------------|
| `2_ABRIR_CAMPANHA.bat`      | `./EDO-Campanha/2_ABRIR_CAMPANHA.sh`                |
| `EDO Campanha.exe`, `ABRIR-CAMPANHA.bat` (v0.1.5.3) | `./EDO-Campanha/2_ABRIR_CAMPANHA.sh` (os `.exe` de `app-v0153*/` e `motor/` são só para Windows) |
| `1_TESTAR_v013.bat` (e anteriores) | `./EDO-Campanha/2_ABRIR_CAMPANHA.sh --self-test-v015` (troque pela versão; resultado em `Campanha/resultado-teste-v015.txt`) |
| `1_COMPILAR.bat` + `2_INSTALAR_BOTS.bat` | `./linux/atualizar-da-main.sh` (compila e instala o WindBot) |
| `1_INSTALAR_BOTS_2004.bat`, `1_INSTALAR_2005.bat`… | `python3 linux/instalar_bots.py <pacote.rar>` |

Se o EDOPro não estiver em `../EDOPro`, `~/ProjectIgnis` ou `~/EDOPro`, defina
`EDOPRO_DIR=/caminho/do/EDOPro`.

## Quick Duel e Editar decks (EDOPro como motor)

Dois botões em *Ações rápidas* do dashboard usam um EDOPro modificado, o `EDOPro-campanha`,
instalado ao lado do EDOPro original (que continua intacto):

- **Quick Duel**: sorteia um duelista `[ANO] ...` até o ano da campanha e abre o EDOPro direto na
  sala, com o bot sentado e as regras da era travadas. Só aparecem os seus decks válidos para a
  sua coleção e época; você escolhe o deck e clica Ready, e o duelo começa sozinho. As recompensas
  vêm do monitor, como num duelo normal. Ao fim, o EDOPro fecha.
- **Editar decks**: abre o editor de decks do EDOPro travado na banlist *Campanha - Minha Colecao*:
  só dá para pôr no deck cartas da sua coleção, nas quantidades que você tem. Ao sair do editor,
  o EDOPro fecha.

Para compilar e instalar o `EDOPro-campanha` (uma vez, ou depois de mudar o patch):

```bash
sudo apt install curl p7zip-full build-essential
./linux/edopro/compilar-edopro.sh
```

O código fica em `../edopro-src` (branch `campanha`); a modificação está em
`linux/edopro/modo-campanha.patch` e o código da Campanha em `EDO-Campanha/Campanha/MotorEdoPro.cs` (código compartilhado com Windows).

## v0.1.5.3 no Linux

- **Música**: toca pelo Wine (MCI). Botão *♪ Música* na barra lateral; pausa sozinha com o
  EDOPro aberto. Para jogar sem música, desligue no botão (fica salvo).
- **Motor**: o Quick Duel e o editor usam o `EDOPro-campanha` nativo (com o *editorfix* da
  v0.1.5.3 já no patch). O `motor/EDOPro-campanha.exe` do repositório é o de Windows.
- **Fotos dos produtos**: as de `Campanha/imagens-produtos/` têm prioridade; as que você já
  baixou ficam no cache do save e continuam valendo para o que não vier no pacote.

## Atualizar quando a main mudar

```bash
./linux/atualizar-da-main.sh
git status            # confira o que mudou
git add -A && git commit -m "Atualiza da main" && git push
```

A `main` tem o jogo com o código normal de Windows; o script só acrescenta o suporte Linux:
faz merge da `main` (conflitos no código do jogo são resolvidos com a versão da main; se vier um patch `.zip` com a pasta `Campanha/`, ele é extraído sobre
`EDO-Campanha/`), confere se as adaptações Linux ainda se aplicam, recompila o WindBot e
o instala no EDOPro com backup. Os bots que você já instalou são preservados: o `bots.json`
é mesclado e decks/perfis existentes não são sobrescritos. Pacotes de bots que estiverem no
repositório (pastas com `duelistas-ANO.json`) também são instalados.

## Instalar pacotes de bots (expansões 2004, 2005, ...)

Equivale aos `1_INSTALAR_*.bat`. Aceita o `.rar` ou a pasta extraída:

```bash
python3 linux/instalar_bots.py ~/Downloads/EDO-Bots-2004.rar --economia EDO-Campanha/Campanha/economia.json
python3 linux/instalar_bots.py ~/Downloads/EDO-Campanha-Expansao-2005-hotfix03.rar
```

Feche o EDOPro antes. Se o pacote trouxer `Gerados-ANO/`, usa os decks já gerados; senão
resolve os nomes das cartas pelo catálogo da Campanha (clique em *Carregar catálogo* antes)
e para, sem alterar nada, se alguma carta não existir, for de depois do ano ou estiver na
zona errada. `--economia` registra as recompensas do pacote (quando houver).
`--so-validar` só confere. O `bots.json` ganha backup (`bots.json.preANO_*.bak`).

## Duelos em grupo (v0.9)

Siga o `EDO-Campanha/LEIA-ME-v09.txt`; no Linux muda só isto:

- Onde ele pede Npcap, basta o `tcpdump` com o `setcap` da instalação.
- Abra a Campanha pelo `2_ABRIR_CAMPANHA.sh`. Se mudar a porta em *Rede / equipe* para uma
  diferente da do EDOPro (`serverport`), feche e abra a Campanha de novo pelo script, que
  passa a capturar a porta nova (ela fica gravada em `Campanha/monitor.json`).
- ZeroTier no Linux: `sudo zerotier-cli join <rede>`. O IP do anfitrião aparece em `ip addr`
  (interface `zt...`).

## Como a adaptação funciona

O código em `EDO-Campanha/Campanha/` é **compartilhado entre Windows e Linux**, incluindo os botões do motor. Na hora de compilar,
`linux/adaptar_campanha.py` copia o código para `EDO-Campanha/out-linux-wine/fonte/` e aplica:

1. **Abrir EDOPro**: procura também o executável Linux `EDOPro` (sem `.exe`) e o inicia
   direto (o Wine executa binários Linux).
2. **Monitor de duelos**: o Npcap não existe no Wine. O script inicia o `tcpdump` em todas as
   interfaces (loopback e LAN/ZeroTier) nas portas do EDOPro e a Campanha lê o `.pcap`
   (variável `EDOCAMP_PCAP`).
3. **Duelos em grupo (v0.9+)**: o anfitrião só aceita como bot uma conexão aberta por um processo
   `WindBot.exe`. No Linux o WindBot roda no Mono, fora do Wine, então o script lista essas
   conexões a cada segundo (`ss`) e a Campanha consulta a lista (`EDOCAMP_WINDBOTS`).
4. **Motor (v0.1.5+)**: no Wine, iniciar um programa Linux não devolve o processo, e a Campanha
   precisa dele para acompanhar o editor e o Quick Duel. O `EDOPro-campanha` é iniciado por uma
   "ponte" (`linux/campanha/LinuxHost.cs`: a própria `Campanha.exe --linux-bridge`) que espera o
   motor fechar. O script também lista os processos Linux (`EDOCAMP_PROCS`) para a Campanha
   saber quando o EDOPro está aberto.
5. **Forja Legendary (v0.7+)**: o `winsqlite3.dll` do Windows 10/11 não existe no Wine;
   o `e_sqlite3.dll` (mesma API) é incluído no build com esse nome.

Também: a pasta de save do Wine (`~/.wine/.../AppData/Local/EDOProgression`) é ligada a
`~/.local/share/EDOProgression`, onde o WindBot (Mono) grava os resultados dos duelos.

Se uma versão nova mudar os trechos que o adaptador procura, ele para e diz qual
adaptação precisa ser revista. Nada é compilado pela metade.
