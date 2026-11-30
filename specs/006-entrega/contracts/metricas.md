# Contrato do script de métricas

## Chamada

```
dotnet run tools/metricas.cs -- [--transcricoes <pasta>] [--ociosidade <minutos>] [--atualizar] [--commits] [--raiz <pasta>]
```

| Opção | Efeito | Padrão |
|---|---|---|
| `--transcricoes` | pasta com os `.jsonl` do Claude Code (e os `subagents/` de cada sessão) | a pasta do Claude Code do projeto atual |
| `--ociosidade` | pausa, em minutos, a partir da qual o tempo é ocioso | 30 |
| `--atualizar` | escreve `metricas-medicao.md` e completa as três colunas de `metricas.md` | só mostra na tela |
| `--commits` | conta os commits de cada feature pelo git e completa a coluna Commits; não lê transcrição | desligado |
| `--raiz` | a raiz do repositório, para os testes usarem pastas de exemplo | a do git |

## Códigos de saída

| Código | Quando |
|---|---|
| 0 | medido (e, com `--atualizar` ou `--commits`, arquivos completados) |
| 2 | pasta de transcrições dentro do repositório, pasta inexistente, nenhuma transcrição, ou argumento desconhecido; nenhum arquivo é alterado |

## Resultado

`metricas-medicao.md`, sem data nem máquina:

```markdown
# Medição das features

Gerada por `dotnet run tools/metricas.cs -- --atualizar`. Não edite à mão. As transcrições ficam só na máquina de quem desenvolveu e não são publicadas.

## Definições
(token, mensagem humana, turno, tempo do agente, espera humana, ocioso, atribuição de mensagem à branch, limite de 30 minutos)

## Por feature
| Feature | Entrada | Saída | Cache criado | Cache lido | Auxiliares | Total | Tempo do agente (min) | Espera humana (min) | Ocioso (min) | Mensagens humanas |

Depois da tabela, uma linha com o total de linhas ilegíveis ignoradas (uma linha ilegível não diz a branch, então a contagem não é por feature).
```

Uma feature sem mensagem aparece como "sem transcrição" em todas as colunas numéricas.

## O que o script nunca faz

Gravar ou mostrar texto de mensagem, entrada de ferramenta, caminho de máquina, nome de usuário, título ou identificador de sessão, em arquivo, na tela ou em erro.
