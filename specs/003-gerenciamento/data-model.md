# Modelo de dados: Gerenciamento de documentos

O que a 003 acrescenta ao modelo da 002 (`specs/002-ingestao/data-model.md`). As decisões que valem para o sistema inteiro estão em `docs/arquitetura.md`, seção "Dados guardados".

## Documento (tabela `documents`): campos que a 003 acrescenta ou altera

| Campo | Tipo | Nulo | Regra |
|---|---|---|---|
| `status` | `text` | não | `Received` na gravação (002). Muda uma vez só, para `Reviewed`, e não volta |
| `updated_at` | `timestamptz` | sim | momento da última alteração do status, em UTC. Nulo até a primeira alteração |
| `deleted_at` | `timestamptz` | sim | momento da exclusão, em UTC. Nulo enquanto o documento não foi excluído. Gravado uma vez só |
| `xmin` | `xid` (sistema) | não | versão da linha. Não é coluna criada pela migration: o PostgreSQL a mantém, e muda a cada `UPDATE` |

Regras:
- Os dados fiscais (tipo, chave, número, série, datas de emissão, participantes, valor, `content_sha256`) não mudam depois de gravados.
- `status` muda só de `Received` para `Reviewed`, uma vez. `Reviewed` não volta.
- `deleted_at` preenchido tira o documento da lista e responde 410 no detalhe, no XML e na alteração. A linha e `document_contents` continuam.
- A exclusão grava só `deleted_at`: não altera `status` nem `updated_at`.

## Índices novos

| Índice | Colunas | Motivo |
|---|---|---|
| `ix_documents_list` | `(issued_at desc, id desc)` onde `deleted_at is null` | ordem da lista e primeira página |
| `ix_documents_issue_date` | `(issue_date)` | filtro de período |
| `ix_documents_issuer_hash` | `(issuer_document_hash)` | filtro do emitente |
| `ix_documents_recipient_hash` | `(recipient_document_hash)` | filtro do segundo participante |
| `ix_documents_access_key_hash` | `(access_key_hash)` | filtro da chave sem o tipo |

O índice único `(type, access_key_hash)` da 002 continua. Não há índice para tipo nem para UF (R4 de `research.md`).

## Objetos de valor e regras (Domain)

| Regra | Onde |
|---|---|
| Transição de status: só `Received` → `Reviewed`; qualquer outra é recusada | `DocumentStatus` e a regra da transição |
| Formato da chave de acesso (44 ou 50 posições) sem o tipo, para o filtro | `AccessKey.IsValidFormat` |

## Consulta (Application)

| Parâmetro | Regra |
|---|---|
| `page` | inteiro de 1 a 1.000.000; padrão 1 |
| `pageSize` | inteiro de 1 a 100; padrão 20 |
| `type` | `Nfe`, `Cte` ou `Nfse` |
| `issuerUf` | uma das 27 UFs |
| `issueDateFrom`, `issueDateTo` | `AAAA-MM-DD`, inclusivas; de não pode passar de até |
| `issuer`, `recipient` | CPF ou CNPJ, com ou sem pontuação, valor completo |
| `accessKey` | chave inteira de 44 ou 50 posições, sem prefixo |

## Versão

Não é guardada: é o `xmin` lido no detalhe e comparado no `PATCH` e no `DELETE`. O valor sai só no cabeçalho `ETag`, nunca no corpo.
