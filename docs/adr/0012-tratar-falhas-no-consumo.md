# 12. Tratar falhas no consumo

Data: 2026-11-30

## Status

Aceito na 004, com ajustes do plano e de uma revisão externa (intervenção 24):

- a fila de erro são duas filas: `error`, com as mensagens válidas que esgotaram as esperas, e `rejected`, com as fora do contrato, sem corpo. O RabbitMQ não deixa pular mensagens ao consumir, então o reprocessamento consome só a `error`;
- a fila do resumo tem limite de entregas (20 por padrão) e dead-letter `at-least-once` para a fila de erro: uma mensagem entregue e não confirmada muitas vezes, por quedas do Worker, não é descartada. As filas de erro e de rejeitadas não têm limite de entregas;
- as cópias levam só os cabeçalhos conhecidos: o identificador, só se for um GUID; o tipo, só se for `DocumentReceived`; o contador; e o número de sequência que o cliente acrescenta para casar a confirmação com a publicação. Um texto livre, mesmo só com dígitos, poderia ser um CPF;
- o motivo da rejeição é um código de uma lista fechada, sem nome de campo nem valor;
- o tempo da espera faz parte do nome da fila, para mudar a configuração sem colidir com a fila já declarada;
- o reprocessamento é o modo `reprocess-errors` do Worker, sem plugin e sem endpoint.

## Contexto

O enunciado pede resiliência no consumo, com retries e backoff (R8). Uma mensagem devolvida à fila volta na hora e, se a falha não passar, o ciclo não acaba. Descartar a mensagem não serve: o evento já saiu do outbox e o documento ficaria fora do resumo.

O dead-letter de uma fila clássica do RabbitMQ não confirma a entrega na fila de destino: a mensagem pode se perder no caminho. As filas quorum têm a estratégia `at-least-once` para isso.

## Decisão

A garantia é entrega pelo menos uma vez, com efeito único no resumo (ADR 11).

Esperas em filas do RabbitMQ, sem consumidor, com TTL e dead-letter de volta para a fila do resumo. As filas são quorum, e as de espera usam dead-letter `at-least-once`. As esperas são configuráveis, com 10 segundos, 1 minuto e 5 minutos como padrão. Depois da última espera, a mensagem vai para a fila de erro.

Numa falha, o Worker publica a cópia na próxima fila de espera, ou na fila de erro, com os headers originais e o contador de tentativas. A publicação é `mandatory`. O Worker só confirma a mensagem original depois da confirmação do broker e sem retorno por falta de rota: o broker confirma também uma mensagem que não chegou a nenhuma fila. Sem essas duas condições, a original volta para a fila.

Mensagem fora do contrato (JSON inválido, campo faltando, tipo desconhecido) vai direto para a fila de erro, sem esperas, porque tentar de novo não muda o resultado. Ela vai sem o corpo: só com o `message-id`, o `type`, o motivo da rejeição e o momento. O corpo de uma mensagem fora do contrato pode trazer qualquer coisa, e a constitution proíbe dado pessoal em fila. Uma mensagem dessas não é reprocessável, então o corpo não faz falta. Como o `message-id` e o `type` também vêm de fora, o Worker só os copia se estiverem no formato esperado; senão, grava os seus. O reprocessamento move de volta só os eventos válidos que esgotaram as tentativas, e as mensagens rejeitadas por contrato ficam onde estão.

Só o consumo tenta de novo. O acesso ao banco não repete por conta própria, para as tentativas não se multiplicarem.

Na subida, o Worker tenta conectar ao RabbitMQ até conseguir. Se a conexão cai depois, a recuperação automática do RabbitMQ.Client reconecta e o consumidor volta.

Reprocessar a fila de erro é mover as mensagens de volta para a fila do resumo. O plano da 004 define como: por código ou pelo plugin shovel. O teste não depende de plugin.

Nomes das filas, chaves de configuração e limites ficam no plano da 004.

## Consequências

Durante a espera, a mensagem fica no broker. O Worker segue com as outras e, se reiniciar, não perde a que espera.

Uma falha que dura mais que a soma das esperas deixa a mensagem na fila de erro até alguém movê-la. Não há alarme.

Se o Worker cai entre a confirmação da cópia e a confirmação da original, a mensagem chega duas vezes, e a inbox cobre (ADR 11).

Filas quorum pedem um pouco mais de disco e memória que as clássicas, inclusive com um nó só.

Testes de integração cobrem: RabbitMQ fora na subida, RabbitMQ reiniciado no meio, contrato inválido, esgotar as esperas e reprocessar a fila de erro.
