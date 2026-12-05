# EDO — Duelist Campaign

Projeto experimental de campanha local para Project Ignis: EDOPro, inspirado em Yu-Gi-Oh! Tag Force.

## Campanha v0.1.5.3 (preview experimental)

- Interface com dashboard, navegação lateral, coleção e diário visual.
- Catálogo histórico até 2026, com boosters, boxes, decks, videogames, mangás, revistas e promoções.
- Loja com busca e filtros, raridades por impressão, pity e recompensas.
- Museu de colecionáveis e imagens dos produtos.
- Forja dos três Deuses Egípcios do anime: 300 cópias excedentes por carta.
- Motor de campanha, ajustes de estabilidade do editor e monitoramento local.
- Launcher com ícone próprio, música com controle de volume e pausa automática durante o uso do EDOPro.
- Progressão por ano, coleção, salvamento e validação de decks.
- Duelos cooperativos experimentais em LAN/ZeroTier; não é um servidor público nem um sistema antitrapaça.

## Integração experimental do motor e Linux

A atualização da branch `linux-version` integra Quick Duel e Editar decks ao dashboard comum, preservando o botão Abrir EDOPro e a validação de duelos existente. O EDOPro modificado é um executável separado, instalado ao lado do EDOPro original; não substitua o original.

- Linux: consulte [instalação, monitor tcpdump e compilação do motor](linux/LEIA-ME-LINUX.md).
- Windows: os novos botões exigem `EDOPro-campanha.exe` na raiz do Project Ignis, compilado com [o patch do modo campanha](linux/edopro/modo-campanha.patch). O executável Windows modificado ainda não foi compilado/validado nesta integração. O EDOPro normal permanece disponível.
- Os novos botões não concedem recompensas diretamente; a campanha continua usando o monitor e as validações existentes.

Esta integração preserva a v0.1.3 e requer testes em ambos os sistemas antes de uma versão estável.

## Instalação (Windows)

1. Feche o EDOPro e a campanha. Faça backup de `%LOCALAPPDATA%\EDOProgression` e das configurações locais.
2. Baixe o repositório ([ZIP da branch edo-campanha](https://github.com/gabrieljoaomacedo2014-tech/Bots-estras-edo-pro/archive/refs/heads/edo-campanha.zip)) e extraia a pasta `EDO-Campanha` inteira.
3. Instale o [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) para Windows e o Npcap para o monitoramento de duelos.
4. Execute `EDO Campanha.exe` ou `ABRIR-CAMPANHA.bat`. Para jogar sem música, use `ABRIR-SEM-MUSICA.bat`.
5. Configure a pasta ProjectIgnis dentro da campanha quando necessário. Preserve as configurações e os bots existentes.

O SDK .NET 10 é necessário para compilar as fontes; os executáveis pré-compilados foram fornecidos no pacote. Não use instaladores de patches históricos sobre a versão atual. A compilação, o motor, os duelos e as imagens ainda precisam de testes no Windows.

## WindBot

- [WindBot Modular v0.5.2](WindBot-Modular-2003/LEIA-ME.txt): integração experimental com Ollama/Qwen 2.5 7B, Pegasus moderno e 15 adversários de 2003, com a correção do instalador.
- O RAR publicado inclui também o pacote do hotfix universal do motor. Ele é independente da campanha.
- Perfis JSON, decks YDK e configuração de recompensas por adversário.
- Para compilar o WindBot, use SDK .NET e Developer Pack .NET Framework 4.8. O modelo é obtido via Ollama (`ollama pull qwen2.5:7b`).

O instalador unificado e o mundo RPG são metas futuras. As estratégias e o modo em equipe ainda precisam de testes reais no Windows.

## Créditos e licenças

O bot deriva de [WindBot Ignite / Project Ignis](https://github.com/ProjectIgnis/windbot), sob GNU AGPL v3 ou posterior. Os avisos originais [LICENSE](WindBot-Modular-2003/WindBot-v04/LICENSE) e [COPYING](WindBot-Modular-2003/WindBot-v04/COPYING) são preservados, incluindo os créditos upstream. Projeto de fãs independente, sem afiliação com Konami ou Project Ignis. As dependências de terceiros mantêm suas próprias licenças.

Trilha Cipher — Kevin MacLeod. Consulte [créditos da música](EDO-Campanha/CREDITOS-MUSICA.txt). Não publique saves, logs pessoais, credenciais, instaladores de terceiros ou modelos de IA.
