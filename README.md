<div align="center">

<img src="docs/banner.svg" alt="Tokímetro" width="100%">

<br>

![Windows 11](https://img.shields.io/badge/Windows-11-0078D4?style=for-the-badge)
![C#](https://img.shields.io/badge/C%23-.NET%204.8-512BD4?style=for-the-badge)
![Versão](https://img.shields.io/badge/vers%C3%A3o-1.10.0-d97757?style=for-the-badge)
[![Licença MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-3fb6a0?style=for-the-badge)](LICENSE)

**Widget flutuante que mostra quanto você já usou do Claude e do ChatGPT / Codex.**<br>
Sessão de 5 h e semana, sem abrir site nem terminal.

[Telas](#-telas) · [Instalar](#-instalação) · [Usar](#️-como-usar) · [Temas](#-temas-e-cores) · [Ajuda](#-problemas-comuns)

<sub>Projeto independente, sem vínculo com Anthropic ou OpenAI</sub>

</div>

---

## ✨ Recursos

| | | |
|:---:|:---:|:---:|
| 📊 **Consumo ao vivo**<br>Percentual e tempo para renovar | ⏱️ **Ritmo esperado**<br>Marcador pelo tempo decorrido | 🚦 **Alertas por cor**<br>Amarelo > 60%, vermelho ≥ 85% |
| 🎨 **22 temas**<br>E 8 opções de cor | 🤝 **Dois serviços**<br>Claude, Codex ou ambos | 🔒 **Sem telemetria**<br>Não lê senha nem token |
| 🖱️ **Detalhes no mouse**<br>Painel completo | 📌 **Sempre no topo**<br>Oculta em tela cheia | 🚀 **Leve**<br>Sem dependências externas |

## 📸 Telas

<div align="center">

**Widget no topo da tela**

<img src="docs/tela-widget.jpg" alt="Widget Tokímetro com consumo do Claude e do Codex" width="322">

**Detalhes ao passar o mouse**

<img src="docs/tela-detalhes.jpg" alt="Painel de detalhes" width="538">

**Configurações**

<img src="docs/tela-configuracoes.jpg" alt="Janela de configurações" width="540">

<sub>Capturas reais, com ícones locais opcionais. Sem eles, o widget usa ícones próprios.</sub>

</div>

## 📋 Requisitos

| Item | Observação |
|---|---|
| Windows 11 | .NET Framework 4.8 já vem incluso |
| [Claude Code](https://code.claude.com/docs) | Para ver o Claude. Login com conta de assinatura |
| [Codex CLI](https://github.com/openai/codex) | Para ver o ChatGPT / Codex |

Basta um dos dois. Não precisa de Visual Studio nem SDK.

## 📦 Instalação

### 1. Preparar o Claude Code (se usa Claude)

Instale o Claude Code, abra o terminal e faça login:

```bat
claude
/login
```

Confira com `/usage`: os percentuais devem aparecer.

> [!WARNING]
> `claude setup-token` pode não trazer os limites. Use `/login`.

### 2. Preparar o Codex (se usa ChatGPT)

```bat
codex login
```

### 3. Baixar o Tokímetro

**Opção rápida:** baixe `Tokimetro.exe` em [Releases](https://github.com/anderson-fogaca/tokimetro/releases/latest) e vá ao passo 5. Para conferir o arquivo, compare com `Tokimetro.exe.sha256`:

```bat
certutil -hashfile Tokimetro.exe SHA256
```

**Ou compile você mesmo:**

Com Git:

```bat
git clone https://github.com/anderson-fogaca/tokimetro.git
cd tokimetro
```

Sem Git: no GitHub, **Code → Download ZIP**. Extraia numa pasta fixa (ex.: `C:\Apps\tokimetro`).

### 4. Compilar

Dê dois cliques em `compilar.cmd`. Ele usa o compilador C# do próprio Windows e gera `Tokimetro.exe`.

### 5. Abrir

Execute `Tokimetro.exe`. Para abrir junto com o Windows: botão direito → **Iniciar com o Windows**.

> [!NOTE]
> O executável não é assinado. Se o SmartScreen avisar, compile você mesmo ou confira o SHA256 do download, depois escolha **Mais informações → Executar assim mesmo**.

### Logotipos (opcional)

O repositório não inclui os logotipos das marcas. Sem eles, o widget mostra ícones próprios (C e G). Para trocar, coloque `logo-claude.png` e `logo-codex.png` (PNG com fundo transparente) ao lado do `.exe`, respeitando as regras de marca de cada empresa.

## 🖱️ Como usar

| Ação | Resultado |
|---|---|
| Passar o mouse | Painel com detalhes |
| Arrastar | Move o widget |
| Botão direito | Menu |
| Ícone da bandeja | Mostra ou oculta |

<details>
<summary><b>📂 Menu completo</b></summary>
<br>

| Item | Função |
|---|---|
| Atualizar agora | Lê o consumo na hora |
| Configurações… | Temas, cores e opções numa janela |
| Ocultar / Mostrar | Esconde o widget |
| Centralizar no topo | Desfaz o arraste |
| Mostrar Claude / ChatGPT | Escolhe os serviços (um sempre fica) |
| Tema / Cor | Aparência |
| Sempre no topo | Mantém sobre outras janelas |
| Ocultar em tela cheia | Some em jogos e vídeos |
| Iniciar com o Windows | Abre no login |
| Avisar novas versões | Opcional, desligado por padrão |
| Sobre o app | Versão, build e autor |
| Sair | Fecha o programa |

Na janela de configurações: Tab ou setas navegam, Enter aciona, Esc fecha.

</details>

### Lendo o widget

- `5H`: sessão. `7D`: semana. `30D`: mês.
- Traço claro: consumo esperado pelo tempo. Barra além dele = ritmo acelerado.
- `—`: sem dado (não significa 0%).
- Anel amarelo: a última leitura falhou.
- Apagado: falha ou leitura com mais de 30 minutos.

Na bandeja, com os dois serviços, a barra de cima é o Claude e a de baixo o ChatGPT / Codex. Com um só, sessão em cima e semana embaixo.

### Planos do ChatGPT

As janelas variam conforme o plano; o widget usa a duração informada pelo Codex. Limites específicos por modelo não aparecem.

## 🎨 Temas e cores

<details>
<summary><b>🖼️ Ver os 22 temas</b></summary>
<br>

| Tema | Descrição |
|---|---|
| Barras | Padrão |
| Anéis | Sessão em destaque, tempo e semana |
| Anel duplo | Fora: sessão. Dentro: semana |
| Linha | Aba fina no topo |
| Preenchido | Pílula que avança conforme o uso |
| Lateral | Tira vertical na borda |
| Espelhado | Claude e Codex partindo do centro |
| Sólido | Pílulas na cor do serviço |
| Gêmeos | Uma pílula por serviço |
| Bolhas | Dois círculos com percentual |
| Torre | Pílulas empilhadas |
| Puro | Ícone e percentual |
| Sublinhado | Percentual com traço |
| Marca | O ícone enche conforme o uso |
| Vidro | Pílula translúcida |
| Empilhado vertical | Um serviço por linha |
| Gomos | Anel em 10 partes |
| Contorno | Borda enche conforme o uso |
| Relógio | Anel mostra o tempo restante |
| Saldo | Quanto resta da sessão |
| Micro | Ícone e barrinha |
| Entalhe | Colado no topo |

</details>

Cores: **Escuro** (padrão), **Claro**, **Igual ao Windows**, **Meia-noite**, **Papel**, **Alto contraste**, **Grafite** e **Névoa**.

## ⚙️ Como funciona

A cada 5 minutos o Tokímetro executa os programas oficiais já instalados:

| Serviço | Comando |
|---|---|
| Claude | `claude --safe-mode -p "/usage" --no-session-persistence` |
| ChatGPT / Codex | `codex app-server` → `account/rateLimits/read` |

Nenhum envia mensagem ao modelo. Falhas seguidas espaçam as tentativas (até 30 min) e a última leitura válida é mantida.

O formato do `/usage` não é documentado e o `app-server` é experimental: uma atualização deles pode quebrar a leitura.

## 🔒 Privacidade

- O Tokímetro não lê senha nem token; cada programa usa o próprio login.
- Não tem telemetria nem servidor próprio.
- Com **Avisar novas versões** ligado, consulta o GitHub uma vez por dia. Desligado (padrão), não acessa a rede por conta própria.
- Dados locais em `%LOCALAPPDATA%\Tokimetro`: preferências, posição, última leitura e `erro.txt`.
- "Iniciar com o Windows" grava uma entrada em `HKCU\...\CurrentVersion\Run`.

## 🩺 Problemas comuns

| Aviso ou sintoma | Solução |
|---|---|
| Instale o Claude Code / o Codex | Instale, ou indique o caminho em `config.txt` |
| Confira o login (Claude) | `claude`, depois `/login` |
| Confira o login (Codex) | `codex login` |
| Leitura falhou | Aguarde; tenta de novo sozinho |
| `compilar.cmd` falhou | Feche o widget (Sair) e rode de novo |
| Widget sumiu | Clique no ícone da bandeja ou use "Centralizar no topo" |

Caminho manual: em `%LOCALAPPDATA%\Tokimetro\config.txt`, com o widget fechado:

```ini
claude=C:\caminho\claude.exe
codex=C:\caminho\codex.exe
```

Ao reportar um erro, anexe `erro.txt` (revise antes: pode conter caminhos com seu nome de usuário).

## ♻️ Atualizar e remover

**Atualizar:** feche o widget, rode `git pull` e `compilar.cmd`.

**Remover:** desmarque "Iniciar com o Windows", escolha "Sair", apague a pasta do programa e `%LOCALAPPDATA%\Tokimetro`.

## 🛠️ Desenvolvimento

C# com WinForms, sem dependências externas.

| Caminho | Conteúdo |
|---|---|
| `src/Widget*.cs` | Janela, menu, bandeja, desenho dos temas |
| `src/Temas.cs` | Tabela de temas e cores |
| `src/Fonte.cs` | Serviço monitorado e ritmo de consulta |
| `src/Consulta.cs` | Localiza e executa os programas |
| `src/Uso.cs` | Interpreta respostas, cálculos e textos |
| `src/Config.cs` | Preferências e leitura salva |
| `src/Atualizacao.cs` | Aviso opcional de versão nova |
| `src/Painel.cs`, `Ajustes.cs`, `Sobre.cs` | Detalhes, configurações, sobre |
| `src/Camada.cs`, `Nativo.cs`, `CoresMenu.cs` | Janela desenhada, Windows, menu |
| `testes/` | Testes automatizados |

Rodar os testes: `testar.cmd`.

Publicar versão: atualize `CHANGELOG.md` e a versão em `src/Widget.cs`, depois envie a tag `vX.Y.Z`.

Sugestões e correções: abra uma *issue* ou *pull request*.

## 📄 Licença

[MIT](LICENSE) © 2026 Anderson Fogaça.

Claude, ChatGPT, Codex e seus logotipos são marcas da Anthropic e da OpenAI. A licença MIT não se aplica a elas.

---

<div align="center">

Feito por <b>Anderson Fogaça</b> · ⭐ Gostou? Deixe uma estrela.

</div>
