# EDO Campanha no Linux

A Campanha é um app Windows Forms. No Linux ela é compilada como app Windows e roda pelo
**Wine**. O WindBot roda direto com **Mono**, chamado pelo EDOPro Linux.

## Instalação (uma vez)

```bash
sudo apt install wine dotnet-sdk-10.0 mono-complete python3 tcpdump unrar rsync git
sudo setcap cap_net_raw,cap_net_admin=eip /usr/bin/tcpdump   # monitor de duelos sem sudo
git clone -b linux-version https://github.com/gabrieljoaomacedo2014-tech/Bots-estras-edo-pro.git
```

## Uso

| Windows (.bat)              | Linux                                               |
|-----------------------------|-----------------------------------------------------|
| `2_ABRIR_CAMPANHA.bat`      | `./EDO-Campanha/2_ABRIR_CAMPANHA.sh`                |
| `1_TESTAR_v07.bat`          | `./EDO-Campanha/2_ABRIR_CAMPANHA.sh --self-test-v07` |
| `1_COMPILAR.bat` + `2_INSTALAR_BOTS.bat` | `./linux/atualizar-da-main.sh` (compila e instala o WindBot) |

Se o EDOPro não estiver em `../EDOPro`, `~/ProjectIgnis` ou `~/EDOPro`, defina
`EDOPRO_DIR=/caminho/do/EDOPro`.

## Atualizar quando a main mudar

```bash
./linux/atualizar-da-main.sh
git status            # confira o que mudou
git add -A && git commit -m "Atualiza da main" && git push
```

O script faz merge da `main`, extrai o `.rar` mais recente (Campanha e hotfix do motor),
confere se as adaptações Linux ainda se aplicam, recompila o WindBot e o instala no EDOPro
com backup.

## Como a adaptação funciona

O código em `EDO-Campanha/Campanha/` fica **igual ao da main**. Na hora de compilar,
`linux/adaptar_campanha.py` copia o código para `EDO-Campanha/out-linux-wine/fonte/` e aplica:

1. **Abrir EDOPro**: procura também o executável Linux `EDOPro` (sem `.exe`) e o inicia
   direto (o Wine executa binários Linux).
2. **Monitor de duelos**: o Npcap não existe no Wine. O script inicia o `tcpdump` na porta do
   servidor local e a Campanha lê o `.pcap` (variável `EDOCAMP_PCAP`).
3. **Forja Legendary (v0.7+)**: o `winsqlite3.dll` do Windows 10/11 não existe no Wine;
   o `e_sqlite3.dll` (mesma API) é incluído no build com esse nome.

Também: a pasta de save do Wine (`~/.wine/.../AppData/Local/EDOProgression`) é ligada a
`~/.local/share/EDOProgression`, onde o WindBot (Mono) grava os resultados dos duelos.

Se uma versão nova mudar os trechos que o adaptador procura, ele para e diz qual
adaptação precisa ser revista. Nada é compilado pela metade.
