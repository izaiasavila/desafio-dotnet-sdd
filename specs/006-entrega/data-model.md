# Modelo de dados: Entrega

A feature não cria tabela, migration nem endpoint. Este documento descreve os dados do script de métricas.

## Entrada (fora do repositório)

| Campo lido | De onde | Uso |
|---|---|---|
| `type` | toda linha | só `user` e `assistant` importam |
| `gitBranch` | linhas de conversa | atribuir a feature |
| `timestamp` | linhas de conversa | tempo do agente, espera humana, ocioso |
| `isMeta`, `isCompactSummary`, `toolUseResult` (presença) | linhas `user` | saber se é mensagem humana |
| `isSidechain` | linhas | agente auxiliar |
| `message.id`, `message.usage.*` | linhas `assistant` | tokens, contados uma vez por identificador |

Nenhum outro campo é guardado. Os arquivos lidos: `*.jsonl` da pasta e `<sessão>/subagents/*.jsonl`.

## Métrica de uma feature

| Campo | Significado |
|---|---|
| feature | `000` a `006`, ou "fora de feature" |
| tokens de entrada, saída, criação de cache, leitura de cache | soma do agente principal, por identificador de mensagem |
| tokens dos auxiliares | as mesmas quatro, dos arquivos de `subagents/` |
| total | soma das quatro do principal e dos auxiliares |
| tempo do agente | minutos, só o principal |
| espera humana | minutos, até 30 de pausa |
| ocioso | minutos acima de 30 de pausa, fora dos dois totais |
| mensagens humanas | quantas mensagens da pessoa a branch teve |
| linhas lidas e ignoradas | quantas linhas de conversa entraram e quantas não foram entendidas |

## Saída

- `docs/estudo-de-caso/metricas-medicao.md`: as definições, o limite de ociosidade e uma tabela com uma linha por feature e uma por "fora de feature". Sem data, sem máquina, em ordem fixa.
- `docs/estudo-de-caso/metricas.md`: as colunas Tokens, Tempo do agente e Espera humana de cada feature, e a coluna Commits, completadas no lugar; as demais colunas e linhas não mudam.
- A tela: um resumo com as mesmas linhas, sem outra informação.
