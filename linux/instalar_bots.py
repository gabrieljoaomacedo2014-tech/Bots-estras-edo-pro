#!/usr/bin/env python3
"""Instala no Linux um pacote de bots da campanha (equivalente aos 1_INSTALAR_*.bat / .ps1).

Uso:
  python3 linux/instalar_bots.py <pacote.rar | pasta do pacote> [opções]

Opções:
  --edopro DIR     pasta do EDOPro (a que contém WindBot/). Padrão: detecta sozinho.
  --catalogo ARQ   catalogo-v4-tcg-completo.json da campanha. Padrão: save do Wine.
  --economia ARQ   economia.json para registrar recompensas do pacote (se o pacote tiver).
  --so-validar     só gera/valida os arquivos, sem tocar no EDOPro.
  -s, --sim        instala sem pedir confirmação.

Formato de pacote suportado (o mesmo dos instaladores Windows):
  duelistas-ANO.json  lista de duelistas: Id (CMP_ANO_*), Name, Strategy, Difficulty, Reward,
                      InsectRace, GoSecond, Main, Extra e os grupos de perfil
                      (Starters, SetMonsters, Bosses, Search, Setup, Hold) com NOMES de cartas.
  Gerados-ANO/        (opcional) decks/perfis já gerados pelo autor; se existir, é usado direto.
  recompensas-ANO.json (opcional, em Gerados-ANO) recompensas por bot para economia.json.

Os nomes das cartas são resolvidos pelo catálogo local da campanha. A instalação para,
sem alterar nada, se uma carta não existir, for ambígua, for de depois do ano, estiver na
zona errada ou houver conflito com arquivos já instalados. Bots já instalados iguais são
mantidos. O bots.json ganha backup antes da troca.
"""
import argparse
import datetime as dt
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import tempfile
import unicodedata
from pathlib import Path

GRUPOS = ["Starters", "SetMonsters", "Bosses", "Search", "Setup", "Hold"]
EXTRA_RE = re.compile(r"Fusion|Synchro|XYZ|Link", re.I)
NAO_MAIN_RE = re.compile(r"Fusion|Synchro|XYZ|Link Monster|Token|Skill", re.I)
# Nome antigo e moderno da MESMA carta (vindo do instalador 2004). Nunca troca de carta.
APELIDOS = [("Red-Eyes Black Dragon", "Red-Eyes B. Dragon"),
            ("Black Dragon's Chick", "Red-Eyes B. Chick"),
            ("Darklord Marie", "Marie the Fallen One"),
            ("Darklord Marie", "Darklord Marie (Updated from: Marie the Fallen One)")]
ROOT = Path(__file__).resolve().parent.parent


def chave(nome: str) -> str:
    s = unicodedata.normalize("NFD", nome)
    return re.sub(r"[^a-zA-Z0-9]", "", s).lower()


def ler_json(p: Path):
    return json.loads(p.read_text(encoding="utf-8-sig"))


def escrever_json(p: Path, dados):
    p.write_text(json.dumps(dados, ensure_ascii=False, indent=4) + "\n", encoding="utf-8")


def sha(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


class Erro(Exception):
    pass


def achar_edopro(arg):
    cands = [arg] if arg else [os.environ.get("EDOPRO_DIR"), ROOT / ".." / "EDOPro",
                               Path.home() / "ProjectIgnis", Path.home() / "EDOPro"]
    for c in cands:
        if c and (Path(c) / "WindBot" / "bots.json").is_file():
            return Path(c).resolve()
    raise Erro("Pasta do EDOPro não encontrada (precisa ter WindBot/bots.json). Use --edopro DIR.")


def achar_catalogo(arg):
    if arg:
        return Path(arg)
    prefix = Path(os.environ.get("WINEPREFIX", Path.home() / ".wine"))
    user = os.environ.get("USER", "")
    for c in [prefix / "drive_c/users" / user / "AppData/Local/EDOProgression/catalogo-v4-tcg-completo.json",
              Path.home() / ".local/share/EDOProgression/catalogo-v4-tcg-completo.json"]:
        if c.is_file():
            return c
    raise Erro("Catálogo da campanha não encontrado. Abra a Campanha, clique em Carregar catálogo e feche.")


def abrir_pacote(arg: str, tmp: Path) -> Path:
    p = Path(arg).resolve()
    if p.suffix.lower() == ".rar":
        if not shutil.which("unrar"):
            raise Erro("Instale o unrar: sudo apt install unrar")
        subprocess.run(["unrar", "x", "-o+", "-idq", str(p), str(tmp) + "/"], check=True)
        p = tmp
    manifestos = sorted(p.rglob("duelistas-*.json"))
    if len(manifestos) != 1:
        raise Erro(f"Esperado 1 arquivo duelistas-ANO.json no pacote; encontrados {len(manifestos)}.")
    return manifestos[0]


def gerar(manifesto: Path, ano: int, catalogo: Path):
    """Resolve nomes -> IDs e gera {id: (ydk, perfil, registro)}."""
    duelistas = ler_json(manifesto)
    cards = ler_json(catalogo).get("Cards") or []
    if len(cards) < 1000:
        raise Erro("Catálogo incompleto. Carregue o catálogo pela Campanha.")
    indice = {}
    for c in cards:
        if c.get("Name"):
            indice.setdefault(chave(c["Name"]), {})[c["Id"]] = c
    for novo, antigo in APELIDOS:
        if chave(novo) not in indice and chave(antigo) in indice:
            indice[chave(novo)] = indice[chave(antigo)]
    limite = dt.date(ano, 12, 31)
    erros, validacao = [], ["Bot\tZona\tID\tCarta\tPrimeiro_TCG"]

    def carta(nome):
        hits = list(indice.get(chave(nome), {}).values())
        if len(hits) != 1:
            raise Erro(f"{nome}: não encontrada ou ambígua no catálogo")
        c = hits[0]
        try:
            data = dt.date.fromisoformat(str(c.get("FirstTcg")))
        except ValueError:
            raise Erro(f"{nome}: data TCG inválida ({c.get('FirstTcg')})")
        if data > limite:
            raise Erro(f"{nome}: lançada depois de {ano} ({c['FirstTcg']})")
        if int(c["Id"]) <= 0 or not c.get("Type"):
            raise Erro(f"{nome}: ID ou tipo inválido")
        return c

    saida, vistos = {}, set()
    for d in duelistas:
        bid = str(d.get("Id", ""))
        if not re.fullmatch(rf"CMP_{ano}_[A-Za-z0-9_]+", bid) or bid in vistos:
            erros.append(f"ID inválido ou duplicado: {bid}")
            continue
        vistos.add(bid)
        if not 20 <= len(d["Main"]) <= 60 or len(d.get("Extra", [])) > 15:
            erros.append(f"{bid}: quantidade inválida de cartas")
            continue
        try:
            main = [carta(n) for n in d["Main"]]
            extra = [carta(n) for n in d.get("Extra", [])]
        except Erro as e:
            erros.append(f"{bid}: {e}")
            continue
        if any(NAO_MAIN_RE.search(c["Type"]) for c in main) or any(not EXTRA_RE.search(c["Type"]) for c in extra):
            erros.append(f"{bid}: carta na zona errada (Main/Extra)")
            continue
        ids = [int(c["Id"]) for c in main + extra]
        if any(ids.count(i) > 3 for i in ids):
            erros.append(f"{bid}: mais de 3 cópias")
            continue
        perfil = {"Id": bid, "Name": d["Name"], "Strategy": d.get("Strategy", ""),
                  "Difficulty": int(d.get("Difficulty", 3)), "Reward": int(d.get("Reward", 0)),
                  "InsectRace": bool(d.get("InsectRace")), "GoSecond": bool(d.get("GoSecond"))}
        for g in GRUPOS:
            perfil[g] = []
            for n in d.get(g, []):
                try:
                    cid = int(carta(n)["Id"])
                except Erro as e:
                    erros.append(f"{bid}/{g}: {e}")
                    continue
                if cid not in ids:
                    erros.append(f"{bid}/{g}: {n} não está no deck")
                perfil[g].append(cid)
        ydk = "\n".join(["#created by EDO Duelist Campaign " + str(ano), "#main", *map(str, ids[:len(main)]),
                         "#extra", *map(str, ids[len(main):]), "!side"]) + "\n"
        registro = {"name": d["Name"], "deck": bid, "difficulty": perfil["Difficulty"], "masterRules": [3, 4, 5]}
        saida[bid] = (ydk, json.dumps(perfil, ensure_ascii=False, indent=4) + "\n", registro)
        for zona, lst in (("Main", main), ("Extra", extra)):
            validacao += [f"{bid}\t{zona}\t{c['Id']}\t{c['Name']}\t{c['FirstTcg']}" for c in lst]
    return saida, erros, validacao, []


def carregar_gerados(pasta: Path, ano: int):
    """Usa os arquivos que o autor já gerou (Gerados-ANO/)."""
    regs = ler_json(pasta / f"bots-{ano}.json")
    saida = {}
    for r in regs:
        bid = r["deck"]
        ydk, perf = pasta / "Decks" / f"{bid}.ydk", pasta / "CampaignProfiles" / f"{bid}.json"
        if not ydk.is_file() or not perf.is_file():
            raise Erro(f"Gerados-{ano} incompleto: falta deck/perfil de {bid}")
        saida[bid] = (ydk.read_text(encoding="utf-8-sig"), perf.read_text(encoding="utf-8-sig"), r)
    recomp = pasta / f"recompensas-{ano}.json"
    return saida, [], [], (ler_json(recomp) if recomp.is_file() else [])


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0])
    ap.add_argument("pacote")
    ap.add_argument("--edopro")
    ap.add_argument("--catalogo")
    ap.add_argument("--economia")
    ap.add_argument("--so-validar", action="store_true")
    ap.add_argument("-s", "--sim", action="store_true")
    a = ap.parse_args()

    with tempfile.TemporaryDirectory() as tmpd:
        manifesto = abrir_pacote(a.pacote, Path(tmpd))
        ano = int(re.search(r"(\d{4})", manifesto.stem).group(1))
        pasta = manifesto.parent
        gerados = pasta / f"Gerados-{ano}"
        print(f"Pacote {ano}: {pasta.name}")
        if (gerados / f"bots-{ano}.json").is_file():
            print(f"Usando arquivos já gerados em Gerados-{ano}/")
            saida, erros, validacao, recompensas = carregar_gerados(gerados, ano)
        else:
            cat = achar_catalogo(a.catalogo)
            print(f"Gerando decks pelo catálogo: {cat}")
            saida, erros, validacao, recompensas = gerar(manifesto, ano, cat)
        if validacao:
            rel = ROOT / "linux" / f"validacao-{ano}.tsv"
            rel.write_text("\n".join(validacao + ["", "Erros:", *erros]) + "\n", encoding="utf-8")
            print(f"Relatório: {rel}")
        if erros:
            for e in erros:
                print("  ERRO", e)
            raise Erro("Validação falhou. Nenhum bot alterado.")
        print(f"Validação OK: {len(saida)} bots.")
        if a.so_validar:
            return 0

        edo = achar_edopro(a.edopro)
        wb = edo / "WindBot"
        if subprocess.run(["pgrep", "-x", "EDOPro"], capture_output=True).returncode == 0:
            raise Erro("Feche o EDOPro antes de instalar.")
        bfile = wb / "bots.json"
        bots = ler_json(bfile)
        if not any(str(b.get("deck", "")).startswith("CMP_") for b in bots):
            raise Erro("bots.json sem bots CMP_ da campanha: instale antes o WindBot modular.")
        hash_antes = sha(bfile)
        novos, iguais = [], 0
        for bid, (ydk, perf, reg) in saida.items():
            dp, pp = wb / "Decks" / f"{bid}.ydk", wb / "CampaignProfiles" / f"{bid}.json"
            registrado = [b for b in bots if b.get("deck") == bid]
            outro_nome = [b for b in bots if b.get("name") == reg["name"] and b.get("deck") != bid]
            if outro_nome:
                raise Erro(f"Nome já registrado com outro deck: {reg['name']}")
            if dp.exists() or pp.exists() or registrado:
                if (dp.is_file() and pp.is_file() and len(registrado) == 1
                        and dp.read_text(encoding="utf-8-sig").split() == ydk.split()):
                    iguais += 1
                    continue
                raise Erro(f"Conflito: {bid} já existe diferente no WindBot. Nada foi alterado.")
            novos.append((dp, ydk, pp, perf, reg))
        print(f"WindBot: {wb}")
        print(f"{len(novos)} bots novos; {iguais} já instalados iguais (mantidos).")
        if not novos:
            print("Nada a instalar.")
            return 0
        if not a.sim and input("Digite S para instalar: ").strip().upper() != "S":
            print("Cancelado.")
            return 0
        stamp = dt.datetime.now().strftime("%Y%m%d_%H%M%S")
        backup = bfile.with_name(f"bots.json.pre{ano}_{stamp}.bak")
        criados = []
        try:
            for dp, ydk, pp, perf, _ in novos:
                for f, txt in ((dp, ydk), (pp, perf)):
                    with open(f, "x", encoding="utf-8") as h:
                        criados.append(f)
                        h.write(txt)
            if sha(bfile) != hash_antes:
                raise Erro("bots.json mudou durante a instalação. Tente de novo com o jogo fechado.")
            shutil.copy2(bfile, backup)
            tmp = bfile.with_suffix(".json.tmp")
            escrever_json(tmp, bots + [n[4] for n in novos])
            os.replace(tmp, bfile)
        except BaseException:
            for f in criados:
                f.unlink(missing_ok=True)
            raise
        print(f"Instalados {len(novos)} bots. Backup: {backup.name}")

        if recompensas and a.economia:
            eco_p = Path(a.economia)
            eco = ler_json(eco_p)
            regras = [r for r in eco.get("BotRewards") or [] if r]
            for r in recompensas:
                if not any(x.get("Engine") == r["Engine"] and not x.get("DeckHash") for x in regras):
                    regras.append(r)
            shutil.copy2(eco_p, eco_p.with_name(f"economia.json.pre{ano}_{stamp}.bak"))
            eco["BotRewards"] = regras
            escrever_json(eco_p, eco)
            print(f"Recompensas registradas em {eco_p}")
        elif recompensas:
            print("Recompensas do pacote não aplicadas (use --economia .../Campanha/economia.json).")
        print("Reabra a Campanha e o EDOPro e escolha a era do pacote.")
    return 0


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Erro as e:
        print("ERRO:", e)
        sys.exit(1)
