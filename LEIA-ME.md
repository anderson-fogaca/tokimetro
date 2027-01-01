# Tokímetro

Mostra o consumo do Claude e do ChatGPT / Codex no Windows 11.

## Usar

1. Abra `Tokimetro.exe`.
2. HUD aparece no topo, centralizado.
3. Passe o mouse: detalhes.
4. Arraste para mover.
5. Botão direito abre o menu.
6. Ícone da bandeja mostra ou oculta.

Lê sozinho a cada 5 minutos.
Menu "Centralizar no topo" desfaz o arraste.
Menu "Ocultar em tela cheia" liga ou desliga.
Menu "Mostrar ChatGPT / Codex" liga ou desliga essa parte.
Usa Claude Code e Codex já instalados e conectados.

## HUD

- `5H`: sessão. `7D`: semana (`30D`: mês).
- Traço claro: consumo esperado pelo tempo.
- `—`: sem dado (não é 0%).
- Anel amarelo: leitura falhou.
- Ícones opcionais: `logo-claude.png` e `logo-codex.png`, ao lado do `.exe`. Sem eles: ponto colorido.

## Temas

Botão direito, "Tema".

- **Barras**: padrão.
- **Anéis**: anel e número grande são a sessão. Ao lado, tempo para renovar. Embaixo, semana. Mostra só ícone.
- **Anel duplo**: anel de fora é sessão, de dentro é semana.
- **Linha**: aba fina colada no topo, só sessão. Arraste só para os lados.
- **Preenchido**: uma pílula por serviço; o fundo avança conforme a sessão. Mostra o tempo para renovar.
- **Lateral**: tira vertical presa à borda, só sessão. Arraste para mudar a altura ou o lado.
- **Espelhado**: Claude à esquerda, Codex à direita, barras partindo do centro. Só sessão.
- **Sólido**: pílulas na cor do serviço, com tempo para renovar. Amarelo e vermelho avisam o limite.
- **Vidro**: pílula translúcida (sem desfoque), só ícone e sessão.
- **Empilhado vertical**: um serviço por linha, só sessão.
- **Gomos**: anel em 10 pedaços ao redor do ícone.
- **Contorno**: a borda de cada pílula enche conforme o uso.
- **Relógio**: anel mostra quanto falta para renovar; número mostra o uso.
- **Saldo**: quanto ainda resta da sessão.
- **Micro**: só ícone e barrinha de uso.
- **Entalhe**: colado no topo da tela; arraste para os lados.
- **Gêmeos**: uma pílula separada para cada serviço, com tempo e barra.
- **Bolhas**: só dois círculos, com anel de uso e percentual.
- **Torre**: pílulas empilhadas, para espaços estreitos.
- **Puro**: só ícone e percentual.
- **Sublinhado**: percentual com traço fino de uso.
- **Marca**: o próprio ícone enche conforme o uso.

## Configurações

Botão direito, "Configurações…", ou o botão do painel: temas, cores e opções numa janela só.
"Mostrar Claude" e "Mostrar ChatGPT / Codex" escolhem quais IAs aparecem; uma sempre fica.
Tab ou setas navegam, Enter aciona, Esc fecha.

## Sobre o app

Menu ou tela de configurações: nome, versão, build (data da compilação) e autor.

## Cor

Botão direito, "Cor": Escuro (padrão), Claro, Igual ao Windows, Meia-noite (azul profundo), Papel (creme), Alto contraste (preto e branco, laranja/ciano) Grafite (medidores cinza) ou Névoa (claro azulado).
Menu e ícone da bandeja não mudam.

## Bandeja

- Com os dois: barra de cima Claude, de baixo ChatGPT / Codex. Cada uma mostra o limite mais usado.
- Só um serviço: sessão em cima, semana embaixo.

## ChatGPT / Codex

- Plus e Business Standard: sessão de 5 h e semana.
- Pro e Business Premium: só semana.
- Conversas no modo Instant não contam no limite.
- No Plus, a cota única com o ChatGPT ainda está chegando às contas. Antes dela, aparece só o uso do Codex.

## Cores

| Cor | Significado |
|---|---|
| Do serviço | Até 60% |
| Amarelo | Acima de 60% |
| Vermelho | 85% ou mais |
| Apagada | Falha ou leitura antiga (30 min) |

## Avisos

| Aviso | O que fazer |
|---|---|
| Instale o Claude Code / o Codex | Instalar, ou indicar caminho em `config.txt` |
| Confira o login (Claude) | Rodar `claude`, depois `/login` |
| Confira o login (Codex) | Rodar `codex login` |
| Leitura falhou | Nada: tenta de novo sozinho |

## Dados

Claude: executa `claude --safe-mode -p "/usage" --no-session-persistence`.
Codex: executa `codex app-server` e pede `account/rateLimits/read`.
Nenhum dos dois envia mensagem ao modelo.
Não lê senha nem token.
Guarda posição e última leitura em `%LOCALAPPDATA%\Tokimetro`.
Para indicar o programa à mão: linhas `claude=` e `codex=` em `config.txt`.
Erro inesperado fica em `erro.txt`, na mesma pasta.

## Remover

1. Desmarque "Iniciar com o Windows".
2. Escolha "Sair".
3. Apague esta pasta e `%LOCALAPPDATA%\Tokimetro`.

## Recompilar

Rode `compilar.cmd`. Usa o compilador do próprio Windows.
