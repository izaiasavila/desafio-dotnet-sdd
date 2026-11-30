# Contrato da rastreabilidade: Fundação

## Chamada

```
dotnet run tools/rastreabilidade.cs -- [--raiz <pasta>] [--executar-verificacoes]
```

| Opção | Efeito |
|---|---|
| sem opção | confere a evidência de cada FR e sai com 0 ou 1 |
| `--raiz` | pasta do repositório, para os testes do script usarem diretórios de exemplo |
| `--executar-verificacoes` | além da conferência, roda os comandos declarados. Usada na validação final da feature |

## O que lê

1. **FR**: toda linha `- **FR-NNN**:` de `specs/<feature>/spec.md`. O identificador completo é `<feature>/FR-NNN`, com os três dígitos do número da feature (`001/FR-012`).
2. **Teste NUnit**: `[Property("Requisito", "001/FR-012")]` em `tests/**/*.cs`. Um atributo por requisito, e um teste pode ter vários.
3. **Script de carga**: `Requisito: 005/FR-003` em `tests/load/*.js`.
4. **Verificação declarada**: `specs/<feature>/verificacoes.txt`.

## Formato de `verificacoes.txt`

Uma verificação por linha, duas partes separadas por ` | `. Linhas vazias e linhas que começam com `#` são ignoradas.

```
# requisito | comando
001/FR-015 | grep -q "## Com Docker" README.md && grep -q "## Sem Docker" README.md
001/FR-017 | grep -rq "\[Test" --include=*.cs tests/FiscalDocuments.UnitTests
```

O comando roda na raiz do repositório e passa se sair com código 0.

## O que falha

| Situação | Mensagem |
|---|---|
| FR sem teste, sem marcador e sem verificação | `001/FR-007: sem evidência` |
| evidência que cita um FR que não existe na spec | `001/FR-099: evidência sem requisito` |
| verificação que sai com código diferente de zero (só com `--executar-verificacoes`) | `001/FR-023: verificação falhou (código 1)` |
| identificador sem o número da feature | `FR-012: identificador sem feature` |

Saída: uma linha por problema e um resumo `N requisitos, M com evidência`. Código de saída 0 se não houve problema.
