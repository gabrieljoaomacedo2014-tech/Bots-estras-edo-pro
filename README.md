# EDO — Duelist Campaign

Projeto experimental de campanha local para Project Ignis: EDOPro, inspirado em Yu-Gi-Oh! Tag Force.

## Componentes

- [EDO Campanha v0.5](EDO-Campanha/LEIA-ME-v05.txt): coleção, moedas, boosters, progressão anual e monitoramento automático de duelos locais.
- [WindBot Modular v0.5.2](WindBot-Modular-2003/LEIA-ME.txt): integração experimental com Ollama/Qwen 2.5 7B, Pegasus moderno e 15 novos adversários de 2003. Inclui a correção do instalador v0.5.2.
- Perfis JSON, decks YDK e configuração de recompensas por adversário.

## Instalação atual (Windows)

Siga os guias dos componentes. O WindBot requer SDK .NET e Developer Pack .NET Framework 4.8 para compilar; a campanha usa SDK .NET 10. O monitor local requer Npcap. O modelo Qwen 2.5 7B é baixado via Ollama (`ollama pull qwen2.5:7b`). Execute os scripts da pasta WindBot e depois abra a campanha. Use duelos locais, não partidas online.

O instalador unificado e o launcher com pré-carregamento da IA são metas futuras, não funcionalidades entregues neste pacote. A integração modular ainda é experimental e precisa de testes no Windows.

## Créditos e licenças

O bot deriva de [WindBot Ignite / Project Ignis](https://github.com/ProjectIgnis/windbot), sob GNU AGPL v3 ou posterior. Os avisos originais [LICENSE](WindBot-Modular-2003/WindBot-v04/LICENSE) e [COPYING](WindBot-Modular-2003/WindBot-v04/COPYING) são preservados, incluindo os créditos upstream. Projeto de fãs independente, sem afiliação com Konami ou Project Ignis. As dependências de terceiros mantêm suas próprias licenças.

Não publique saves, logs pessoais, credenciais, instaladores de terceiros ou modelos de IA.
