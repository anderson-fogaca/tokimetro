# Mudanças

## 1.10.0

### Adicionado
- Aviso opcional de versão nova (desligado por padrão).
- Release com notas do CHANGELOG e conferência da versão.

### Corrigido
- Aviso de login vindo pela saída de erro é reconhecido.
- `config.txt` e última leitura gravados de forma atômica.

### Interno
- Executável menor: ícone comprimido, sem cópia dupla.
- GitHub Actions atualizadas e Dependabot.

## 1.9.0

### Adicionado
- Ícones próprios (C e G) quando não há arquivos de logotipo.
- `testar.cmd` e testes de configuração, temas e login.
- GitHub Actions: testa, compila e publica Release com SHA256.

### Corrigido
- Saída desconhecida do `/usage` aparece como "Leitura falhou", não "Confira o login".
- Versão informada ao Codex segue a do aplicativo.
- `erro.txt` acumula erros (até 64 KB).

### Interno
- Temas e cores numa tabela única (`src/Temas.cs`).
- `Widget.cs` dividido em arquivos menores.

## 1.8.0

- Primeira versão pública.
