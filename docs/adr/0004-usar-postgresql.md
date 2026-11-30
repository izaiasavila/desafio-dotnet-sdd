# 4. Usar PostgreSQL

Data: 2026-11-30

## Status

Aceito

## Contexto

O enunciado pede para escolher entre SQL e MongoDB e justificar (R2). Cada documento é gravado uma vez só, mesmo que chegue de novo. A listagem filtra por data, CPF/CNPJ, UF, tipo e status. O evento de cada documento precisa ser gravado junto com o documento. O resumo diário soma documentos que podem chegar ao mesmo tempo.

## Decisão

Usar PostgreSQL com EF Core e o provedor Npgsql.

No MongoDB, gravar o documento e o evento juntos pede uma transação com vários documentos, que só funciona em replica set, inclusive na máquina de desenvolvimento. No PostgreSQL, os dois entram no mesmo `SaveChanges`. Os campos filtrados têm formato fixo, lido do XML, e cabem em colunas com índice. Um índice único barra o documento duplicado, e `INSERT ... ON CONFLICT` soma o resumo sem corrida.

As migrations são aplicadas na subida da API e do Worker. O EF Core 9 em diante pega um lock do banco antes de migrar, então dois processos subindo juntos não aplicam a mesma migration duas vezes. Um teste de integração confere isso.

## Consequências

A API depende só do PostgreSQL para subir e para responder.

O banco cresce com os XMLs. Se o volume crescer, os arquivos podem ir para um armazenamento de objetos, e o banco guarda a referência.
