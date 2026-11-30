# 11. Montar o resumo diário no Worker

Data: 2026-11-30

## Status

Aceito na 004, com dois ajustes. `GET /api/summaries` exige `date` (`AAAA-MM-DD`) e aceita o filtro opcional `issuerUf`. O valor do resumo é `numeric(28,2)`, exato até 26 inteiros e 2 decimais do banco ao JSON, porque o `decimal` do .NET tem 28 a 29 dígitos significativos; o ajuste veio de uma revisão externa (intervenção 24).

## Contexto

O consumidor precisa fazer algo útil com o evento (R3). O resumo diário soma, por dia de emissão, tipo e UF do emitente, quantos documentos chegaram e o valor total. O outbox pode publicar o mesmo evento duas vezes, o RabbitMQ pode entregar de novo, e eventos do mesmo dia chegam ao mesmo tempo (R7).

## Decisão

O Worker consome o evento e envia um comando, como a API faz no upload.

O dia do resumo é a data local da emissão (ADR 15).

Numa transação, o Worker registra o id do documento numa inbox. Se o id já estava lá, o evento é repetido e o resumo não muda. Se é novo, soma no resumo de forma atômica, sem ler e regravar. A mensagem só é confirmada no RabbitMQ depois do commit.

A inbox não é limpa. Ela guarda algumas dezenas de bytes por documento, e sem limpeza a idempotência vale para qualquer mensagem antiga, inclusive as que voltam da fila de erro.

O resumo conta documentos recebidos. Excluir um documento não diminui o resumo, porque ele foi recebido naquele dia.

`GET /api/summaries` devolve o resumo de um dia.

## Consequências

Com o Worker parado, os eventos esperam e o upload continua.

Eventos repetidos não alteram o resumo, e eventos simultâneos do mesmo dia não se sobrescrevem. Testes conferem os dois casos.

A API e o Worker dividem o banco e o contrato do evento e são publicados juntos.
