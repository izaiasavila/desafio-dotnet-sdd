# Pesquisa: Processamento assíncrono dos documentos

Decisões da Phase 0. Cada uma diz o que foi escolhido, por quê e o que foi descartado. Nenhuma dúvida ficou aberta.

## R1. Pacotes

**Decisão**: nenhum pacote novo. O `RabbitMQ.Client` 7.2.2 já está em `Directory.Packages.props` e em `docs/dependencias.md`, com a licença `Apache-2.0 OR MPL-2.0` (passa pela regra do `OR`), usado pelos testes. A `Infrastructure` passa a referenciá-lo, e a coluna "Projeto" da linha dele em `docs/dependencias.md` muda para `Infrastructure e IntegrationTests`. O Worker usa o SDK web e o framework do ASP.NET Core, sem pacote a mais (ADR 20).

**Por quê**: a política de licenças e de versões (ADR 21) fica intacta. A regra de camada impede o RabbitMQ na Application e na Api, e a Infrastructure é o lugar dele.

**Descartado**: MassTransit, NServiceBus e Polly (a política de espera mora nas filas do próprio broker, e o ADR 12 manda repetir só no consumo); Hangfire e Quartz (o Worker só tem laços simples).

## R2. Seleção concorrente do outbox

**Decisão**: o publicador abre uma transação, seleciona o lote com `SELECT ... FROM outbox_messages WHERE sent_at IS NULL ORDER BY created_at, id LIMIT @lote FOR UPDATE SKIP LOCKED`, publica cada evento com confirmação, marca como enviado os que o broker confirmou e faz o commit. Dois Workers não pegam a mesma linha, porque as linhas travadas do outro são puladas. Se o Worker cai no meio, a transação volta e os eventos continuam pendentes, e o consumidor aceita a repetição (ADR 11).

Padrões: lote de 100, intervalo de 2 segundos entre consultas quando o lote vem vazio.

**Por quê**: é o mecanismo nativo do PostgreSQL para fila em tabela, sem coluna de dono nem serviço de lock.

**Descartado**: coluna `locked_by` com expiração (mais estado e mais um caso de falha); lock consultivo por Worker (serializa em vez de dividir); `LISTEN/NOTIFY` (acorda o laço mais cedo, mas não resolve a concorrência e acrescenta uma conexão).

## R3. Publicação com confirmação

**Decisão**: canal com `publisherConfirmationsEnabled` e `publisherConfirmationTrackingEnabled`, e `BasicPublishAsync` com `mandatory: true`. A chamada só volta depois da confirmação do broker, e lança exceção se o broker devolver a mensagem por falta de rota (`PublishReturnException`) ou recusar a confirmação (nack). Em qualquer exceção o evento fica pendente e o lote é encerrado: o que já foi confirmado antes dele é marcado.

**Por quê**: é exatamente o que o ADR 9 e a arquitetura pedem: o broker confirma também a mensagem que não chegou a fila alguma, então só a confirmação sem retorno vale como feita.

**Descartado**: confirmar em lote com `WaitForConfirms` (mais rápido, mas mistura qual evento falhou); publicar sem `mandatory`.

## R4. Topologia

**Decisão**: tudo sob um prefixo configurável (`documents` por padrão), que também isola os testes.

| Item | Nome | Argumentos |
|---|---|---|
| exchange direta dos eventos | `{prefixo}.events` | durável |
| fila do resumo | `{prefixo}.summary` | quorum, ligada a `{prefixo}.events` pela chave `document.received` |
| exchange direta da volta | `{prefixo}.retry` | durável, liga as esperas à fila do resumo pela chave `summary` |
| fila de espera *n* | `{prefixo}.summary.wait.{ms}` | quorum, `x-message-ttl` = ms, `x-dead-letter-exchange` = `{prefixo}.retry`, `x-dead-letter-routing-key` = `summary`, `x-dead-letter-strategy` = `at-least-once`, `x-overflow` = `reject-publish` |
| fila de erro (esgotadas) | `{prefixo}.summary.error` | quorum |
| fila de rejeitadas (contrato) | `{prefixo}.summary.rejected` | quorum |

As esperas não têm consumidor. A cópia vai para a espera pela exchange padrão, com a chave igual ao nome da fila. O tempo em milissegundos está no nome, então mudar a configuração cria filas novas sem colidir com as declaradas.

**Limite de entregas**: a fila quorum conta as entregas sem confirmação (por exemplo, quando o Worker cai com a mensagem em mãos) e, ao passar do limite, descarta a mensagem se não houver destino. Por isso a fila do resumo tem `x-delivery-limit` (`Messaging:DeliveryLimit`, 20) e dead-letter `at-least-once` para a exchange `{prefixo}.dead`, ligada à fila de erro pela chave `error`; a mensagem chega lá com o corpo e os cabeçalhos originais, e o reprocessamento a devolve. As filas de erro e de rejeitadas têm `x-delivery-limit` = -1, sem limite, para o reprocessamento interrompido nunca descartar nada.

**Por quê**: é o desenho do ADR 12. O `at-least-once` do dead-letter só existe em fila quorum e exige `reject-publish`. O limite de entregas foi acrescentado depois de uma revisão externa do plano.

**Descartado**: o plugin de mensagem atrasada (`delayed-message`) e o shovel (dependem de plugin que o teste não pode assumir).

## R5. Fluxo do consumidor

**Decisão**: consumo da `{prefixo}.summary` com confirmação manual e `prefetch` configurável (10 por padrão). Para cada entrega:

1. valida o contrato (R6). Se inválido: publica a cópia sanitizada em `rejected` (R7), com confirmação e `mandatory`, e só então confirma a original.
2. se válido: envia o comando de soma. Sucesso ou "já somado": confirma a original.
3. se o comando lançar exceção: lê `x-attempt` (0 se não existir), com *k* = `x-attempt` + 1. Se *k* ≤ número de esperas, publica a cópia, com os headers originais e `x-attempt` = *k*, na espera *k*. Senão, publica na `error` com `x-attempt` = *k*. A cópia leva o corpo original e só os cabeçalhos conhecidos (`message-id` e `type` no formato esperado, `content-type` e `x-attempt`); qualquer outro cabeçalho da mensagem é descartado, porque também vem de fora. O cliente do broker acrescenta `x-dotnet-pub-seq-no`, o número de sequência do acompanhamento de confirmações; ele é gerado pela biblioteca, não vem da mensagem, e desligá-lo exigiria casar confirmações e retornos à mão. A original só é confirmada depois da confirmação da cópia, sem retorno por falta de rota. Se a cópia falha, a original é devolvida à fila (`nack` com `requeue`).

Com as três esperas padrão, um evento é tentado quatro vezes antes de ir para `error`.

**Por quê**: ADR 12. A falha vira estado do próprio broker, então reiniciar o Worker não perde a mensagem que espera.

**Descartado**: devolver à fila na hora (ciclo sem fim); descartar (perde o documento do resumo); contador num banco (mais um estado para manter).

## R6. Contrato do evento

**Decisão**: o corpo é um objeto JSON com exatamente `documentId`, `type`, `issueDate`, `issuerUf` e `totalAmount`. Fora do contrato, e portanto rejeitado, é: JSON inválido ou que não é objeto, corpo acima de 4 KiB, campo faltando, campo a mais, campo repetido, `documentId` que não é um identificador, `type` fora de `Nfe`, `Cte` e `Nfse`, `issueDate` que não é uma data `AAAA-MM-DD` real, `issuerUf` fora das 27 UFs, `totalAmount` que não é número, é negativo, passa de 15 inteiros ou tem mais de 2 decimais.

**Por quê**: o ADR 10 fixa a lista exata de campos, e um campo a mais é o caminho de um dado pessoal chegar à fila.

## R7. Mensagem rejeitada, sem o corpo

**Decisão**: a cópia para `rejected` leva corpo vazio e os headers `x-reject-reason` (um código da lista fechada: `json_invalido`, `nao_e_objeto`, `corpo_grande_demais`, `campo_ausente`, `campo_a_mais`, `campo_repetido`, `valor_invalido`, `tipo_desconhecido`), `x-rejected-at` (UTC), `message-id` e `type`. O `message-id` só é copiado se for um GUID; senão o Worker grava um GUID novo. O `type` só é copiado se for `DocumentReceived`; senão grava `unknown`. A primeira versão desta decisão aceitava qualquer texto alfanumérico, e a revisão externa apontou que os 11 dígitos de um CPF passariam. O motivo é sempre um código da lista fechada e nunca cita valor nem nome de campo: o nome de um campo a mais também vem de fora e poderia carregar um dado pessoal.

**Por quê**: ADR 12 e constitution III. O identificador e o tipo também vêm de fora, então só passam se tiverem o formato esperado.

## R8. Soma idempotente e atômica

**Decisão**: numa transação, `INSERT INTO summarized_documents (document_id) VALUES (@id) ON CONFLICT DO NOTHING`. Se nenhuma linha foi inserida, o evento é repetido e nada mais acontece. Se foi inserida, `INSERT INTO daily_summaries (...) VALUES (...) ON CONFLICT (day, type, issuer_uf) DO UPDATE SET document_count = daily_summaries.document_count + 1, total_amount = daily_summaries.total_amount + EXCLUDED.total_amount`, e commit. A unicidade é pelo documento, não pela mensagem.

**Por quê**: o `ON CONFLICT DO UPDATE` com expressão soma de forma atômica, sem ler e regravar, então eventos simultâneos do mesmo dia não se sobrescrevem. O valor é `numeric(28,2)`: até 26 inteiros e 2 decimais cabem exatos no `decimal` do .NET, então nada se arredonda entre o banco e o JSON. A inbox e a soma na mesma transação fazem as duas mudanças ou nenhuma.

**Descartado**: ler e regravar com versão (conflitos e repetição); trigger no banco (esconde a regra); limpar a inbox (ADR 11 manda não limpar).

## R9. Consulta do resumo

**Decisão**: `GET /api/summaries?date=AAAA-MM-DD`, com o filtro opcional `issuerUf`, com `documents:read`, devolve as linhas do dia ordenadas por tipo e UF, a quantidade e o valor total do dia. Dia sem documentos: 200 com lista vazia e totais zero. `date` ausente ou fora do formato: 400 com `errors` por parâmetro, sem o valor. A leitura usa projeção sem rastreamento.

**Por quê**: ADR 11 e arquitetura. A linha do dia, tipo e UF é chave primária, então o dia inteiro é uma varredura de poucas linhas.

## R10. Reprocessamento

**Decisão**: o Worker aceita o argumento `reprocess-errors`. Nesse modo ele não consome nem publica o outbox: consome a `{prefixo}.summary.error`, publica cada mensagem de volta na `{prefixo}.events` com `x-attempt` zerado, com confirmação e `mandatory`, confirma a original depois e termina quando a fila esvazia, imprimindo só a quantidade devolvida. Interromper no meio não perde mensagem, porque a original só sai depois da cópia confirmada, e uma mensagem devolvida duas vezes é absorvida pela inbox.

**Por quê**: é a escolha do clarify (modo do Worker, sem endpoint) e a mensagem de `error` é válida por construção, então não precisa filtrar.

## R11. Conexão e reconexão

**Decisão**: a conexão é criada com recuperação automática e recuperação de topologia ligadas. Na subida, um laço tenta conectar a cada 5 segundos até conseguir, sem derrubar o processo. Depois de conectado, as quedas são tratadas pela recuperação do cliente: os canais voltam e o consumidor é registrado de novo. Se o publicador encontra o canal fechado, falha o lote atual, que continua pendente.

**Por quê**: ADR 12. A subida sem broker não é erro de configuração (FR-023).

## R12. Saúde do Worker

**Decisão**: o Worker usa o host web só para `/health/live` e `/health/ready`, numa porta própria (5090 por padrão). O `/ready` verifica o banco (3 segundos, como na API) e se a conexão com o broker está aberta. A resposta é só o estado, em texto simples. O código de `HealthEndpoints` passa da Api para a `Infrastructure`.

**Por quê**: ADR 20. Um só código para as duas saídas evita divergência.

## R13. Subir o Worker nos testes

**Decisão**: o Worker expõe `WorkerHost.Build(args, configuração)`, que devolve o host sem iniciá-lo. O `Program` só o chama. Os testes de integração usam o `WorkerHost` com um banco só da classe, um prefixo de filas único e esperas de centenas de milissegundos. Os testes de queda e volta do broker usam um contêiner RabbitMQ próprio, que o teste para e reinicia; sem Docker (servidor local por variável de ambiente) eles ficam marcados como ignorados com a razão.

**Por quê**: o `Program` público de dois projetos no mesmo assembly de teste seria ambíguo, e o prefixo isola as filas sem criar vhost.

## R14. Logs

**Decisão**: o Worker registra com `LoggerMessage`, só identificadores, contadores, o código do motivo e durações. Nunca registra o corpo da mensagem, a mensagem de exceção do processamento do evento (que poderia repetir um valor) nem o `x-reject-reason` além do código.
