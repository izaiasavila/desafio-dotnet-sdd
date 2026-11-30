# Contrato da matriz requisito → prova

## Geração e conferência

| Comando | Efeito |
|---|---|
| `dotnet run tools/rastreabilidade.cs -- --matriz` | escreve `docs/matriz-requisitos.md` |
| `dotnet run tools/rastreabilidade.cs -- [--executar-verificacoes]` | como hoje, e falha se `docs/matriz-requisitos.md` existir e for diferente do que o código atual gera |

A falha diz: `docs/matriz-requisitos.md desatualizada: rode "dotnet run tools/rastreabilidade.cs -- --matriz"`.

## Arquivo

Sem data, sem nome de máquina e em ordem ordinal do identificador, para ser igual em qualquer máquina.

```markdown
# Matriz requisito → prova

Gerada por `tools/rastreabilidade.cs --matriz`. Não edite à mão.

| Requisito | Provas |
|---|---|
| 001/FR-001 | teste `tests/.../ArquivoTests.cs` `NomeDoMetodo`; verificação `comando` |
| 005/FR-002 | carga `tests/load/cenarios.js` |

Total: N requisitos, todos com pelo menos uma prova.
```

## Regras de coleta

- **teste**: cada `[Property("Requisito", "NNN/FR-xxx")]` em arquivo `.cs` de `tests/`, com o caminho relativo e o nome do primeiro método (ou da classe) declarado depois do atributo;
- **carga**: cada comentário `Requisito: NNN/FR-xxx` em `tests/load/*.js`, com o caminho;
- **verificação**: cada linha de `specs/NNN-*/verificacoes.txt`, com o comando;
- um critério de sucesso (`NNN/SC-xxx`) não entra na matriz, como não entra na conferência de hoje.
