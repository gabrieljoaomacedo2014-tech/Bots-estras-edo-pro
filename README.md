# EDO — Duelist Campaign

Projeto experimental de campanha local para Project Ignis: EDOPro, inspirado em Yu-Gi-Oh! Tag Force.

## Campanha v0.1.3 (preview experimental)

- Interface renovada: dashboard azul-marinho e dourado, ícone próprio, navegação lateral, coleção com miniaturas e diário visual.
- Correção WFO1000 na propriedade Accent do painel WinForms.
- Loja com filtros combináveis por categoria, ano, nome, preço e busca por carta.
- Expansão histórica do catálogo até 2026, com foco de revisão até 2016; receitas ainda pendentes são registradas nos relatórios.
- Raridades por impressão TCG, com Master Duel como referência secundária quando disponível. Pity SR+/UR+/SCR+ de 4/10/20 pacotes, configurável e persistente.
- Progressão histórica por ano, coleção, moedas, recompensas e monitoramento automático.
- Loja histórica com boosters, boxes, decks fechados e raridades; revistas, mangás, videogames e promoções.
- Museu dos colecionáveis adquiridos e fotos dos produtos.
- Forja de Legendary Cards: os três Deuses Egípcios do anime custam 300 cópias excedentes cada; preserva três cópias das cartas normais.
- Salvamento automático/manual e validação de decks por época e coleção.
- Duelos cooperativos em LAN/ZeroTier: times de 1 a 3 humanos contra 1 a 3 bots, com pelo menos três participantes; recompensa integral por jogador. Anfitrião recebe automaticamente e convidados importam o comprovante após a partida. O formato 1x1 permanece disponível.

A v0.1.3 é experimental e mantém as regras da v0.9. Não é um servidor público nem um sistema antitrapaça. Não suporta Relay, PvP ou melhor de três no modo cooperativo. Os comprovantes são para amigos de confiança.

## Integração experimental do motor e Linux

A atualização da branch `linux-version` integra Quick Duel e Editar decks ao dashboard comum, preservando o botão Abrir EDOPro e a validação de duelos existente. O EDOPro modificado é um executável separado, instalado ao lado do EDOPro original; não substitua o original.

- Linux: consulte [instalação, monitor tcpdump e compilação do motor](linux/LEIA-ME-LINUX.md).
- Windows: os novos botões exigem `EDOPro-campanha.exe` na raiz do Project Ignis, compilado com [o patch do modo campanha](linux/edopro/modo-campanha.patch). O executável Windows modificado ainda não foi compilado/validado nesta integração. O EDOPro normal permanece disponível.
- Os novos botões não concedem recompensas diretamente; a campanha continua usando o monitor e as validações existentes.

Esta integração preserva a v0.1.3 e requer testes em ambos os sistemas antes de uma versão estável.

## Instalação (Windows)

Use a pasta atualizada [EDO-Campanha/](EDO-Campanha/). Consulte [LEIA-ME v0.1.3](EDO-Campanha/LEIA-ME-v013.txt) e [auditoria de receitas](EDO-Campanha/AUDITORIA-v013-RECEITAS.csv). A auditoria integral ainda está pendente.

Instale o SDK .NET 10 e o Npcap. Feche a campanha, faça backup de `%LOCALAPPDATA%\EDOProgression` e preserve configurações locais personalizadas antes de atualizar. Execute `EDO-Campanha/1_TESTAR_v013.bat` para compilar e testar, depois `2_ABRIR_CAMPANHA.bat` para jogar. As fotos em cache e os saves ficam fora do repositório.

Os antigos arquivos RAR v0.7 e PATCH v0.9 são históricos e não incluem a interface atual. Não execute o sincronizador antigo sobre a versão atual.

## WindBot

- [WindBot Modular v0.5.2](WindBot-Modular-2003/LEIA-ME.txt): integração experimental com Ollama/Qwen 2.5 7B, Pegasus moderno e 15 adversários de 2003, com a correção do instalador.
- O RAR publicado inclui também o pacote do hotfix universal do motor. Ele é independente da campanha.
- Perfis JSON, decks YDK e configuração de recompensas por adversário.
- A v0.1.3 da campanha não exige reinstalação dos bots. Para compilar o WindBot, use SDK .NET e Developer Pack .NET Framework 4.8. O modelo é obtido via Ollama (`ollama pull qwen2.5:7b`).

O instalador unificado, o launcher e o mundo RPG são metas futuras. As estratégias e o modo em equipe ainda precisam de testes reais no Windows.

## Créditos e licenças

O bot deriva de [WindBot Ignite / Project Ignis](https://github.com/ProjectIgnis/windbot), sob GNU AGPL v3 ou posterior. Os avisos originais [LICENSE](WindBot-Modular-2003/WindBot-v04/LICENSE) e [COPYING](WindBot-Modular-2003/WindBot-v04/COPYING) são preservados, incluindo os créditos upstream. Projeto de fãs independente, sem afiliação com Konami ou Project Ignis. As dependências de terceiros mantêm suas próprias licenças.

Não publique saves, logs pessoais, credenciais, instaladores de terceiros ou modelos de IA.
