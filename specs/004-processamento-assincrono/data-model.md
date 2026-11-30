# Modelo de dados: Processamento assíncrono dos documentos

O que a 004 acrescenta ao modelo das features anteriores. As decisões que valem para o sistema inteiro estão em `docs/arquitetura.md`, seção "Dados guardados".

## Resumo do dia (tabela `daily_summaries`)

| Campo | Tipo | Nulo | Regra |
|---|---|---|---|
| `day` | `date` | não | data local da emissão (ADR 15). Parte da chave primária |
| `type` | `text` | não | `Nfe`, `Cte` ou `Nfse`. Parte da chave primária |
| `issuer_uf` | `char(2)` | não | uma das 27 UFs. Parte da chave primária |
| `document_count` | `bigint` | não | quantidade de documentos somados. Começa em 1 na criação da linha |
| `total_amount` | `numeric(28,2)` | não | soma dos valores, com duas casas. Até 26 inteiros: cabe exato no `decimal` do .NET, que tem 28 a 29 dígitos significativos, então o valor é o mesmo no banco, na soma, na leitura e no JSON |

Chave primária `(day, type, issuer_uf)`. Não há dado pessoal. O resumo nunca diminui.

## Documento já somado (tabela `summarized_documents`)

| Campo | Tipo | Nulo | Regra |
|---|---|---|---|
| `document_id` | `uuid` | não | chave primária. O identificador do documento, que vem do evento |

Só o identificador. Nunca é limpa (ADR 11).

## Evento a publicar (tabela `outbox_messages`): índices novos

| Índice | Colunas | Motivo |
|---|---|---|
| `ix_outbox_pending` | `(created_at, id)` onde `sent_at is null` | seleção do lote de pendentes na ordem de gravação |
| `ix_outbox_sent_at` | `(sent_at)` onde `sent_at is not null` | limpeza dos enviados antigos |

As colunas e o corpo do evento são os da 002. O Worker só preenche `sent_at` e apaga as linhas enviadas há mais que a retenção.

## Mensagem (broker)

| Campo | Conteúdo |
|---|---|
| propriedades AMQP | `message-id` (id da linha do outbox), `type` = `DocumentReceived`, `content-type` = `application/json`, entrega persistente |
| corpo | `documentId`, `type`, `issueDate`, `issuerUf`, `totalAmount`, nada mais (ADR 10) |
| header `x-attempt` | número de falhas até aqui. Ausente na primeira entrega |
| header `x-reject-reason`, `x-rejected-at` | só na fila de rejeitadas |

## Contrato do evento (Application)

| Campo | Regra |
|---|---|
| `documentId` | identificador (GUID) |
| `type` | `Nfe`, `Cte` ou `Nfse` |
| `issueDate` | data real no formato `AAAA-MM-DD` |
| `issuerUf` | uma das 27 UFs |
| `totalAmount` | número de 0 a 15 inteiros e até 2 decimais |

## Consulta do resumo (Application)

| Parâmetro | Regra |
|---|---|
| `date` | obrigatória, `AAAA-MM-DD`, data real |
| `issuerUf` | opcional, uma das 27 UFs |
