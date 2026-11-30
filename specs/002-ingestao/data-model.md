# Modelo de dados: Ingestão de documentos

O que a 002 guarda e como cada dado é protegido. As decisões que valem para o sistema inteiro estão em `docs/arquitetura.md`, seção "Dados guardados". Aqui estão as tabelas, as colunas e as restrições desta fatia.

## Documento (tabela `documents`)

| Campo | Tipo | Nulo | Regra |
|---|---|---|---|
| `id` | `uuid` | não | UUID v7 gerado pela aplicação. Chave primária |
| `type` | `text` | não | `Nfe`, `Cte` ou `Nfse` |
| `access_key_hash` | `bytea` | não | 32 bytes: HMAC-SHA256 da chave de acesso normalizada, com o rótulo `chave:` |
| `access_key` | `text` | não | 44 caracteres (NF-e e CT-e) ou 50 (NFS-e), sem o prefixo `NFe`, `CTe` ou `NFS`. Com `*` nas posições do documento quando a chave contém CPF |
| `number` | `text` | não | NF-e e CT-e: `[1-9][0-9]{0,8}`. NFS-e: `[1-9][0-9]{0,12}` |
| `series` | `text` | não | NF-e e CT-e: `0` a `999` sem zero à esquerda. NFS-e: até 5 dígitos |
| `issued_at` | `timestamptz` | não | instante da emissão em UTC |
| `issue_date` | `date` | não | data local da emissão, como escrita no XML, sem conversão |
| `issuer_document_hash` | `bytea` | não | 32 bytes: HMAC do CPF ou CNPJ normalizado do emitente, com o rótulo `cpfcnpj:` |
| `issuer_document` | `text` | não | CNPJ normalizado em claro, ou CPF na forma `***.456.789-**` |
| `issuer_uf` | `char(2)` | não | uma das 27 UFs, sem `EX` |
| `recipient_document_hash` | `bytea` | sim | 32 bytes, como o do emitente. Nulo se o participante falta ou é estrangeiro |
| `recipient_document` | `text` | sim | como o do emitente. Nulo quando o hash é nulo |
| `total_amount` | `numeric(17,2)` | não | até 15 inteiros e 2 decimais |
| `content_sha256` | `bytea` | não | 32 bytes: SHA-256 dos bytes recebidos |
| `status` | `text` | não | `Received` na gravação |
| `received_at` | `timestamptz` | não | momento do recebimento, em UTC |

Índice único sobre `(type, access_key_hash)`. Não há outros índices nesta feature.

Regras:
- `recipient_document_hash` e `recipient_document` são nulos juntos ou presentes juntos.
- O CPF nunca é gravado em claro fora do XML cifrado: nem em `issuer_document` e `recipient_document`, nem em `access_key`.
- `number`, `series` e a UF seguem os formatos da seção "Regras fiscais" de `docs/arquitetura.md`.

## Conteúdo cifrado (tabela `document_contents`)

| Campo | Tipo | Nulo | Regra |
|---|---|---|---|
| `document_id` | `uuid` | não | chave primária e chave estrangeira para `documents.id` |
| `key_id` | `text` | não | identificador da chave que cifrou, uma das de `Encryption:Keys` |
| `nonce` | `bytea` | não | 12 bytes aleatórios, novos a cada gravação |
| `ciphertext` | `bytea` | não | o XML recebido, cifrado. Mesmo tamanho do XML |
| `tag` | `bytea` | não | 16 bytes de autenticação |

O dado associado da cifra é o `id` do documento em 16 bytes. Um conteúdo copiado para outro documento não decifra.

## Evento a publicar (tabela `outbox_messages`)

| Campo | Tipo | Nulo | Regra |
|---|---|---|---|
| `id` | `uuid` | não | UUID v7. Chave primária. Vira o `message-id` na 004 |
| `type` | `text` | não | `DocumentReceived` |
| `payload` | `jsonb` | não | os cinco campos do evento, abaixo |
| `created_at` | `timestamptz` | não | gravado junto do documento, na mesma transação |
| `sent_at` | `timestamptz` | sim | nulo enquanto pendente. Nesta feature fica sempre nulo |

Corpo do evento (`payload`), campos exatos e nenhum outro:

```json
{ "documentId": "0193…", "type": "Nfe", "issueDate": "2026-05-10", "issuerUf": "PE", "totalAmount": 1500.00 }
```

Nenhum campo traz CPF, CNPJ, chave de acesso, nome ou endereço (ADR 10).

## Objetos de valor (Domain)

| Campo | Regra |
|---|---|
| `CpfCnpj.valor` | remove a pontuação (pontos, barra e traço) e não troca letras: o CNPJ alfanumérico só vale em maiúsculas. Aceita CPF `[0-9]{11}` e CNPJ `[A-Z0-9]{12}[0-9]{2}`, não confere dígito. Devolve a forma de exibição: CNPJ em claro, CPF `***.456.789-**` |
| `AccessKey.valor` | aceita 44 posições `[0-9]{6}[A-Z0-9]{12}[0-9]{26}` para NF-e e CT-e, e 50 posições `[0-9]{9}[A-Z0-9]{14}[0-9]{27}` para NFS-e. Diz se contém CPF e devolve a forma de exibição, com `*` nas posições do documento do emitente |
| `Uf.valor` | uma das 27 siglas |
| `Money.valor` | decimal não negativo, até 15 inteiros e 2 decimais |

Quando a chave contém CPF:
- NF-e e CT-e: o emitente é `emit/CPF`, ou as posições 7 a 9 da chave são `000`. Máscara nas posições 7 a 20.
- NFS-e: a posição 9 vale `1`. Máscara nas posições 10 a 23.

## Cliente

Não é guardado. Vem da claim `sub` do token e serve só para particionar o limite de envios.
