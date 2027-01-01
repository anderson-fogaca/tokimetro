# Mudanças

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
