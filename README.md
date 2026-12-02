# EDO — Duelist Campaign

Projeto experimental de campanha local para Project Ignis: EDOPro, inspirado em Yu-Gi-Oh! Tag Force.

## Campanha v0.9 (experimental)

- Progressão histórica por ano, coleção, moedas, recompensas e monitoramento automático.
- Loja histórica com boosters, boxes, decks fechados e raridades; revistas, mangás, videogames e promoções.
- Museu dos colecionáveis adquiridos e fotos dos produtos.
- Forja de Legendary Cards: os três Deuses Egípcios do anime custam 300 cópias excedentes cada; preserva três cópias das cartas normais.
- Salvamento automático/manual e validação de decks por época e coleção.
- Duelos cooperativos em LAN/ZeroTier: times de 1 a 3 humanos contra 1 a 3 bots, com pelo menos três participantes; recompensa integral por jogador. Anfitrião recebe automaticamente e convidados importam o comprovante após a partida. O formato 1x1 permanece disponível.

A v0.9 é experimental. Não é um servidor público nem um sistema antitrapaça. Não suporta Relay, PvP ou melhor de três no modo cooperativo. Os comprovantes são para amigos de confiança.

## Instalação (Windows)

Os pacotes publicados estão na raiz:

1. [Base da campanha atualizada](EDO-Campanha-v07-Legendary-COMPLETO.rar) — apesar do nome v0.7, o arquivo inclui componentes da loja e do museu v0.8.
2. [PATCH v0.9](EDO-Campanha-v09-Duelos-em-Grupo-PATCH.zip) — extraia sobre a pasta da campanha atualizada, não sobre a v0.5.

Alternativamente, use o código em `EDO-Campanha/`. Caso a pasta ainda não contenha `Campanha/GroupV09.cs`, reconstrua as fontes a partir dos dois arquivos publicados:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\sincronizar-campanha-v09.ps1 -Verificar
```

O script requer 7-Zip e SDK .NET 10. Copia apenas arquivos do projeto, sem acessar o save ou a instalação local do EDOPro. A opção `-Verificar` compila e executa os autotestes antes de copiar. Confira `git status` antes de publicar alterações.

Abra `EDO-Campanha/1_TESTAR_v09.bat` para testar e `2_ABRIR_CAMPANHA.bat` para jogar. Feche a campanha antes de compilar. O monitor requer Npcap. Faça backup de `%LOCALAPPDATA%\EDOProgression` antes de atualizar. As fotos em cache e os saves ficam fora do repositório.

## WindBot

- [WindBot Modular v0.5.2](WindBot-Modular-2003/LEIA-ME.txt): integração experimental com Ollama/Qwen 2.5 7B, Pegasus moderno e 15 adversários de 2003, com a correção do instalador.
- O RAR publicado inclui também o pacote do hotfix universal do motor. Ele é independente da campanha.
- Perfis JSON, decks YDK e configuração de recompensas por adversário.
- A v0.9 da campanha não exige reinstalação dos bots. Para compilar o WindBot, use SDK .NET e Developer Pack .NET Framework 4.8. O modelo é obtido via Ollama (`ollama pull qwen2.5:7b`).

O instalador unificado, o launcher e o mundo RPG são metas futuras. As estratégias e o modo em equipe ainda precisam de testes reais no Windows.

## Créditos e licenças

O bot deriva de [WindBot Ignite / Project Ignis](https://github.com/ProjectIgnis/windbot), sob GNU AGPL v3 ou posterior. Os avisos originais [LICENSE](WindBot-Modular-2003/WindBot-v04/LICENSE) e [COPYING](WindBot-Modular-2003/WindBot-v04/COPYING) são preservados, incluindo os créditos upstream. Projeto de fãs independente, sem afiliação com Konami ou Project Ignis. As dependências de terceiros mantêm suas próprias licenças.

Não publique saves, logs pessoais, credenciais, instaladores de terceiros ou modelos de IA.
