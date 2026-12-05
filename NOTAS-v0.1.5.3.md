# EDO Campanha v0.1.5.3 — notas da próxima atualização

Pacote local revisado em 05/12/2026. Estas notas registram a versão recebida; a publicação integral dos arquivos ainda está pendente. A branch `edo-campanha` é o destino da atualização integral. No momento, ela ainda contém os arquivos da versão anterior; o pacote v0.1.5.3 não foi enviado. A branch `main` e as branches Linux são preservadas.

## Novidades verificadas no pacote

- Aplicativo Windows v0.1.5.3, com executável de abertura e ícone próprio.
- Compilações com música e sem música; trilha com controle de volume e pausa automática enquanto o EDOPro está aberto.
- Alterações no monitoramento e na integração do motor, com correções relacionadas à estabilidade do editor.
- Catálogo histórico ampliado com videogames, mangás e revistas; o pacote contém 193 imagens JPG de produtos.
- Os três Deuses Egípcios do anime continuam custando 300 cópias excedentes por carta.
- Preservação dos recursos de loja, raridades, pity e progressão histórica.

## Instalação quando os arquivos da v0.1.5.3 forem publicados

1. Feche a campanha e o EDOPro e faça backup de `%LOCALAPPDATA%\EDOProgression` e das configurações locais.
2. Baixe o repositório e extraia a pasta `EDO-Campanha` completa, mantendo suas subpastas.
3. Instale o .NET 10 Desktop Runtime e o Npcap, quando necessário para o monitoramento.
4. Execute `EDO Campanha.exe` ou `ABRIR-CAMPANHA.bat`. Para iniciar sem música, use `ABRIR-SEM-MUSICA.bat`.
5. Se necessário, configure a pasta ProjectIgnis na campanha.

A compilação e os duelos ainda precisam de validação no Windows. O pacote de publicação deve excluir ambientes virtuais, backups e arquivos de depuração, preservando os bots e as demais branches. A trilha Cipher é creditada a Kevin MacLeod; consulte `CREDITOS-MUSICA.txt` no pacote.
