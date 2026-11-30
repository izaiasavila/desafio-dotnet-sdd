# Comparação com o projeto anterior

Registro do estudo de caso. Não é fonte para spec, plano nem código: o desenho deste repositório está em `docs/arquitetura.md` e nos ADRs.

O `desafio-dotnet` resolveu o mesmo enunciado antes deste repositório. No passo 000, o README e os ADRs dele foram lidos para saber o que funcionou e que defeitos ele teve. O código dele não foi lido nem copiado. Os XMLs de exemplo dele também não são reaproveitados: não têm o modelo nem campos obrigatórios dos leiautes, e os exemplos deste repositório nascem na 002 a partir das regras fiscais da arquitetura.

## Escopo a mais

Itens que o projeto anterior não tinha. A comparação de esforço separa estes itens do escopo comum.

| Item | ADR | Feature |
|---|---|---|
| `KeyId` na cifra, troca de chave sem recifrar | 7 | 002 |
| CPF só como HMAC e forma mascarada fora do XML, inclusive na chave de acesso | 8 | 002 |
| Data local da emissão separada do instante UTC | 15 | 002 |
| 422 para todo valor fora do limite, nunca 500 | 16 | 001, 002 |
| Escopo `documents:xml` para o download | 13 | 003 |
| Filtro pela chave de acesso | 8 | 003 |
| Outbox publicado pelo Worker, API dependendo só do PostgreSQL | 9 | 004 |
| Limpeza do outbox | 9 | 004 |
| Contrato do evento validado, inválido direto para a DLQ | 12 | 004 |
| Health checks da API e do Worker | 20 | 001, 004 |
| Teste de licenças e auditoria de vulnerabilidades no CI | 21 | 001 |
| Teste que exige escopo em todo endpoint de `/api` | 13 | 001 |
| Prova de integridade depois da carga com 2 APIs e 2 Workers | 11 | 005 |

## Decidido antes das features

Para separar o que o agente derivou em cada feature do que foi aprovado de antemão:

- aceitos no passo 000: ADRs 1, 2, 3, 4, 7, 8, 9, 10, 13, 15, 16, 19 e 21;
- propostos no passo 000, ratificados ou ajustados no PR da feature: ADRs 5, 18 e 20 na 001; 6 e 17 na 002; 14 na 003; 11, 12 e 20 na 004.

Tudo o que não está nesses ADRs nem em `docs/arquitetura.md` nasce na spec e no plano de cada feature.

## Medidas do projeto anterior

87 commits (74 + 13 merges), 13 PRs, 11 migrations, 16 ADRs (3 alterados depois), 99 testes, 2.026 linhas em `src` e 1.380 em `tests`, 2 commits `fix`, 1 `refactor` e 2 retrabalhos.

Carga com k6, nas mesmas condições da seção "Limites de desempenho" de `docs/arquitetura.md`:

| Endpoint | p95 |
|---|---|
| Envio | 13 ms |
| Listagem | 69 ms |
| Detalhe | 9 ms |
| Resumo | 8 ms |
| Download do XML | 5 ms |

Tempo e tokens: ainda não registrados aqui.

## Ressalvas

- Este projeto herda o que se aprendeu no primeiro.
- O escopo é maior (tabela acima).
- A carga roda na mesma máquina, com os mesmos cenários e o mesmo volume.
