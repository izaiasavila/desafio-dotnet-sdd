# 9. Publicar eventos com outbox

Data: 2026-11-30

## Status

Aceito

## Contexto

Cada documento gravado gera um evento no RabbitMQ (R3). O banco e o broker não participam da mesma transação. Se o processo grava o documento e cai antes de publicar, o documento fica fora do resumo. Se publica antes e a gravação falha, o evento aponta para um documento que não existe.

## Decisão

Gravar o evento num outbox, na mesma transação do documento. Isso nasce na ingestão (002), antes de existir quem publique.

O Worker publica, a API não. Ele lê os eventos pendentes, publica no RabbitMQ e só marca como enviado depois da confirmação do broker (publisher confirms). Uma mensagem que o broker não consegue rotear continua pendente. Dois Workers rodando juntos não publicam o mesmo evento ao mesmo tempo. O Worker também apaga os eventos enviados depois de um período de retenção.

O mecanismo de seleção concorrente, o tamanho do lote, o intervalo e a retenção ficam no plano da 004.

## Consequências

A API depende só do PostgreSQL. Com o RabbitMQ ou o Worker fora do ar, o upload continua, e os eventos esperam no banco.

Se o Worker cai entre a confirmação do broker e a marcação, o evento sai de novo. A entrega é pelo menos uma vez, e o consumidor aceita o mesmo evento mais de uma vez (ADR 11).

Eventos pendentes não têm contador de tentativas nem fila de erro no outbox. O enunciado não pede, e o broker fora do ar é o único motivo esperado para um evento ficar pendente.
