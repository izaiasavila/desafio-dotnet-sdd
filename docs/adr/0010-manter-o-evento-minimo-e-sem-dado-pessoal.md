# 10. Manter o evento mínimo e sem dado pessoal

Data: 2026-11-30

## Status

Aceito

## Contexto

A mensagem do evento fica na fila, aparece no painel do broker e nos logs, lugares onde nada é cifrado. A chave de acesso e o CPF/CNPJ do emitente podem trazer CPF (ADR 8).

## Decisão

O evento `DocumentReceived` leva só o que o resumo usa: `documentId`, `type`, `issueDate`, `issuerUf` e `totalAmount`. Com isso o Worker soma sem consultar o documento e sem decifrar nada.

Nas propriedades AMQP, o `message-id` é o id da mensagem do outbox, o `type` é `DocumentReceived`, o `content-type` é `application/json` e a entrega é persistente.

Um teste fixa a lista exata de campos da mensagem publicada.

## Consequências

A fila e os logs do Worker não guardam dado pessoal.

Quem precisar de mais dados busca o documento pelo id na API.

Um campo novo no evento quebra o teste até entrar na lista, o que obriga a perguntar se ele pode trazer dado pessoal.
