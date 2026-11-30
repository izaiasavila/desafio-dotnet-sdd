# Contrato de mensageria: Processamento assíncrono dos documentos

O que trafega no RabbitMQ. O corpo do evento é o do ADR 10 e da 002. O prefixo dos nomes vem de `Messaging:Prefix` (`documents` por padrão).

## Topologia

| Item | Nome | Papel |
|---|---|---|
| exchange | `{prefixo}.events` | direta. O Worker publica aqui, com a chave `document.received`, e o reprocessamento também |
| fila | `{prefixo}.summary` | quorum, ligada à exchange dos eventos, com limite de entregas (`Messaging:DeliveryLimit`, 20 por padrão) e dead-letter `at-least-once` para a fila de erro quando o limite estoura. O consumidor lê daqui |
| exchange | `{prefixo}.retry` | direta. As esperas devolvem as mensagens por ela, com a chave `summary` |
| filas de espera | `{prefixo}.summary.wait.{ms}` | uma por espera configurada, sem consumidor, com TTL de `{ms}` e dead-letter `at-least-once` para a exchange da volta |
| exchange | `{prefixo}.dead` | direta. A fila do resumo manda para ela, com a chave `error`, a mensagem que estourou o limite de entregas |
| fila de erro | `{prefixo}.summary.error` | mensagens válidas que esgotaram as esperas, e as que estouraram o limite de entregas, com os dados originais. Sem limite de entregas |
| fila de rejeitadas | `{prefixo}.summary.rejected` | mensagens fora do contrato, sem o corpo. Sem limite de entregas |

Todas as filas são quorum e duráveis, e toda publicação é persistente, com confirmação do broker e `mandatory`.

## Mensagem de evento

Propriedades: `message-id` (o identificador da linha do outbox), `type` = `DocumentReceived`, `content-type` = `application/json`, `delivery-mode` = persistente.

```json
{ "documentId": "0193c5a2-7b1e-7c3a-9d4f-5e6a7b8c9d0e", "type": "Nfe", "issueDate": "2026-05-10", "issuerUf": "PE", "totalAmount": 1500.00 }
```

Exatamente esses cinco campos. Qualquer outro, ou falta de um, é rejeição por contrato.

## Falha no processamento (evento válido)

Com *k* = `x-attempt` + 1 e *n* o número de esperas:

| Condição | Destino da cópia | Headers da cópia |
|---|---|---|
| *k* ≤ *n* | `{prefixo}.summary.wait.{ms da espera k}` | os originais mais `x-attempt` = *k* |
| *k* > *n* | `{prefixo}.summary.error` | os originais mais `x-attempt` = *k* |

A cópia leva o corpo original e só os cabeçalhos conhecidos: `message-id` e `type` (pelas mesmas regras da rejeição, abaixo), `content-type` e `x-attempt`. Qualquer outro cabeçalho que a mensagem tenha trazido é descartado. O `RabbitMQ.Client` acrescenta `x-dotnet-pub-seq-no`, um número de sequência que ele gera para casar a confirmação ou o retorno do broker com a publicação; ele não vem da mensagem original e também aparece na cópia para as rejeitadas. A mensagem original só é confirmada depois da confirmação do broker da cópia e sem retorno por falta de rota; senão volta para a fila.

## Rejeição por contrato

A cópia vai para `{prefixo}.summary.rejected` sem corpo, com:

| Header ou propriedade | Conteúdo |
|---|---|
| `message-id` | o original só se for um GUID; senão um GUID gerado pelo Worker. Um identificador livre, mesmo só com dígitos, pode ser um CPF |
| `type` | `DocumentReceived` se for esse o original; senão `unknown`. Um tipo livre pode ser um nome |
| `x-reject-reason` | só um código de uma lista fechada, nunca nome de campo nem valor: um de `json_invalido`, `nao_e_objeto`, `corpo_grande_demais`, `campo_ausente`, `campo_a_mais`, `campo_repetido`, `valor_invalido`, `tipo_desconhecido` |
| `x-rejected-at` | o momento da rejeição, em UTC, ISO 8601 |

Sem esperas: tentar de novo não muda o resultado.

## Reprocessamento

`reprocess-errors` consome `{prefixo}.summary.error`, publica cada mensagem em `{prefixo}.events` com `x-attempt` removido, confirma a original depois da cópia confirmada e termina quando a fila esvazia. `{prefixo}.summary.rejected` não é tocada.
