---

description: "Lista de tarefas da feature 004-processamento-assincrono"
---

# Tarefas: Processamento assíncrono dos documentos

**Entrada**: documentos de design em `/specs/004-processamento-assincrono/`

**Pré-requisitos**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Testes**: obrigatórios. Toda user story tem tarefas de teste, e elas vêm antes do código: escrever o teste, rodar e ver falhar, só então implementar. Cada tarefa de teste cita os FR e SC que cobre. Cada teste declara o requisito com o atributo NUnit `[Property("Requisito", "004/FR-012")]`, com o número da feature, um por requisito coberto. Requisito que não cabe num teste automatizado fica em `verificacoes.txt` (tarefa T070).

**Teste existente**: não altere um teste que já existe para fazer a implementação passar. Se o teste está errado, a spec muda primeiro, e o PR registra a mudança. Dois testes anteriores mudam nesta feature: os de migration da 001 e da 002 (T012), porque a quarta migration muda a contagem esperada: isso entra na lista de testes alterados do PR, com esta justificativa.

**Organização**: as tarefas são agrupadas por user story, para que cada história seja implementada e testada de forma independente. Os componentes que todas as histórias usam (contrato do evento, política de espera, portas, tabelas e a saúde compartilhada) estão na fase Foundational.

<!--
  Idioma: escreva tudo em português do Brasil.

  Ficam em inglês, porque as skills implement, analyze e converge leem esses formatos:
  - os títulos "## Phase N: ..." (o /speckit-converge calcula a próxima fase a partir deles
    e acrescenta "## Phase N: Convergence");
  - os nomes Setup, Foundational, User Story e Polish & Cross-Cutting Concerns nos títulos;
  - o formato da tarefa "- [ ] T001 [P] [US1] Descrição com caminho do arquivo";
  - os IDs T###, [P], [US1] e os IDs de requisito FR-### e SC-###.
-->

## Formato: `[ID] [P?] [Story] Descrição`

- **[P]**: pode rodar em paralelo (arquivos diferentes, sem dependências)
- **[Story]**: a user story a que a tarefa pertence (US1 a US6)
- Tarefas de teste citam os requisitos cobertos (ex.: "cobre FR-001, SC-002")
- Citações `data-model.md` `Entidade.campo` apontam para a definição canônica das restrições

## Convenções de caminho

Os projetos estão em `docs/arquitetura.md`, seção "Camadas", e os arquivos de cada um em `plan.md`, seção "Project Structure". Os testes de unidade ficam em `tests/FiscalDocuments.UnitTests/Messaging/` e os de integração em `tests/FiscalDocuments.IntegrationTests/Messaging/`.

## Phase 1: Setup (infraestrutura compartilhada)

**Objetivo**: o projeto Worker e o apoio de teste que todas as histórias usam

- [X] T001 Criar o projeto `src/FiscalDocuments.Worker/FiscalDocuments.Worker.csproj` (SDK web, referências só a Application e Infrastructure), com `Program.cs` que só chama `WorkerHost.Build`, `WorkerHost.cs` que monta o host sem iniciá-lo, `appsettings.json` e `appsettings.Development.json` (conexões do `docker-compose.yml`, com a credencial padrão da imagem), e acrescentá-lo ao `FiscalDocuments.slnx` e às referências dos projetos de teste de integração e de arquitetura, que carregam o assembly do Worker. O de unidade não o referencia: dois `appsettings.json` (Api e Worker) iriam para a mesma pasta e um sobrescreveria o outro
- [X] T002 Fazer a `Infrastructure` referenciar o `RabbitMQ.Client` (versão já central em `Directory.Packages.props`) e mudar a coluna "Projeto" da linha dele em `docs/dependencias.md` para `Infrastructure e IntegrationTests`, sem pacote novo (depende de T001)
- [X] T003 [P] Criar o apoio de teste do Worker em `tests/FiscalDocuments.IntegrationTests/Messaging/WorkerTestHost.cs` (sobe o `WorkerHost` com um banco só da classe, um prefixo de filas único, esperas de centenas de milissegundos e lote pequeno, e expõe o endereço de saúde, numa porta livre que o teste escolhe, já que a configuração não aceita a porta zero) e em `tests/FiscalDocuments.IntegrationTests/Messaging/BrokerProbe.cs` (declara e inspeciona filas, conta e lê mensagens, publica uma mensagem crua na exchange dos eventos), sem alterar nenhum teste existente (depende de T001)
- [X] T004 [P] Criar `tests/FiscalDocuments.IntegrationTests/Messaging/DedicatedBroker.cs`, um contêiner RabbitMQ só do teste, com porta fixa, que o teste para e reinicia; sem Docker (servidor local por variável de ambiente), ele marca o teste como ignorado com a razão (depende de T001)

---

## Phase 2: Foundational (pré-requisitos que bloqueiam)

**Objetivo**: contrato do evento, política de espera, portas, tabelas, migration e saúde compartilhada, de que todas as histórias dependem

**CRÍTICO**: nenhuma user story começa antes do fim desta fase


### Testes da fase (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "004/FR-###")]` para cada requisito que cobre.

- [X] T005 [P] Teste de unidade do contrato do evento em `tests/FiscalDocuments.UnitTests/Messaging/DocumentReceivedContractTests.cs`: o evento válido, cada motivo de rejeição (`json_invalido`, `nao_e_objeto`, `corpo_grande_demais`, `campo_ausente`, `campo_a_mais`, `campo_repetido`, `valor_invalido`, `tipo_desconhecido`) com pelo menos um caso cada, o limite de 4 KiB, e que o motivo é só o código, sem nome de campo nem valor, conforme `data-model.md` `Contrato do evento.documentId`, `Contrato do evento.type`, `Contrato do evento.issueDate`, `Contrato do evento.issuerUf` e `Contrato do evento.totalAmount`; cobre FR-001, FR-016
- [X] T006 [P] Teste de unidade da sanitização em `tests/FiscalDocuments.UnitTests/Messaging/MessageSanitizerTests.cs`: identificador copiado só se for um GUID e tipo só se for `DocumentReceived`, senão um GUID gerado e `unknown`, inclusive para um CPF só com dígitos e um nome só com letras, e só os cabeçalhos conhecidos (`message-id`, `type`, `content-type`, `x-attempt`) sobrevivem a uma cópia; cobre FR-014, FR-016, FR-017
- [X] T007 [P] Teste de unidade da política de espera em `tests/FiscalDocuments.UnitTests/Messaging/RetryPolicyTests.cs`: com *k* = tentativas + 1, a falha *k* vai para a espera *k* se *k* é no máximo o número de esperas, senão para a fila de erro; quatro tentativas com as três esperas padrão; esperas configuradas diferentes; nome da fila de espera com o tempo em milissegundos; cobre FR-013, FR-014
- [X] T008 Rodar os testes T005 a T007 e confirmar que falham, guardando a saída da falha em `specs/004-processamento-assincrono/evidencias/fundacao-vermelho.txt` (princípio II)

### Implementação da fase

- [X] T009 [P] Criar em `src/FiscalDocuments.Application/Events/` o contrato do `DocumentReceived` (validação com os motivos de rejeição), a sanitização de identificador, tipo e cabeçalhos e a política de espera (depende de T008)
- [X] T010 [P] Criar em `src/FiscalDocuments.Application/Documents/Ports/` as portas `IOutboxStore` (lote de pendentes, marcar enviados, apagar os antigos), `IEventPublisher`, `ISummaryStore` (somar uma vez só) e `IDaySummaryQueries` (depende de T008)
- [X] T011 Criar as tabelas e os índices: as linhas e a configuração do EF de `daily_summaries` e `summarized_documents` e os dois índices de `outbox_messages`, e gerar a migration `ProcessamentoAssincrono` com `dotnet ef migrations add ProcessamentoAssincrono --project src/FiscalDocuments.Infrastructure --startup-project src/FiscalDocuments.Api --output-dir Persistence/Migrations`, conforme `data-model.md` `Resumo do dia.day`, `Resumo do dia.type`, `Resumo do dia.issuer_uf`, `Resumo do dia.document_count`, `Resumo do dia.total_amount` e `Documento já somado.document_id`
- [X] T012 Atualizar os dois testes que contam as migrations, `tests/FiscalDocuments.IntegrationTests/Persistence/MigrationTests.cs` (001) e `tests/FiscalDocuments.IntegrationTests/Documents/IngestionMigrationTests.cs` (002), para esperar `Fundacao`, `Ingestao`, `Gerenciamento` e `ProcessamentoAssincrono`, porque o FR-024 e o modelo de dados acrescentam a quarta migration (depende de T011); registrar a justificativa na lista de testes alterados do PR
- [X] T013 [P] Mover `HealthEndpoints` de `src/FiscalDocuments.Api/Health/` para `src/FiscalDocuments.Infrastructure/Health/`, sem mudar o comportamento, e atualizar o `Program.cs` da Api, para a Api e o Worker usarem o mesmo código de saúde; os testes de saúde da 001 não mudam
- [X] T014 Rodar os testes T005 a T007 e os de migration e de saúde e confirmar que passam sem alterar nenhum deles (exceto os de T012)

---

## Phase 3: User Story 1 - Publicar os eventos dos documentos recebidos (Priority: P1)

**Meta**: o Worker publica cada evento do outbox uma vez, com confirmação do broker, e a API segue sem depender dele

**Teste independente**: gravar documentos, ligar o Worker e conferir a fila, os pendentes, dois Workers e a limpeza


### Testes da User Story 1 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "004/FR-###")]` para cada requisito que cobre.

- [X] T015 [P] [US1] Teste de unidade do caso de uso em `tests/FiscalDocuments.UnitTests/Messaging/PublishPendingHandlerTests.cs` com portas falsas: publica cada evento do lote, marca só os confirmados, para o lote na primeira falha ou retorno por falta de rota e deixa o resto pendente; cobre FR-001, FR-002
- [X] T016 [P] [US1] Teste de integração do publicador em `tests/FiscalDocuments.IntegrationTests/Messaging/OutboxPublisherTests.cs` com o Worker e o RabbitMQ reais: cada evento sai uma vez na fila do resumo com `message-id`, `type`, `content-type`, entrega persistente e exatamente os cinco campos, `sent_at` só depois da confirmação, evento sem fila ligada continua pendente e sai quando a fila volta, e um documento enviado pela API sem broker nem Worker responde 201 e fica pendente; cobre FR-001, FR-002, FR-005
- [X] T017 [P] [US1] Teste de integração de concorrência em `tests/FiscalDocuments.IntegrationTests/Messaging/ConcurrentPublishTests.cs`: dois Workers sobre o mesmo banco, 50 eventos pendentes, 20 repetições, cada evento publicado por um só e uma vez na fila; cobre FR-003, SC-002
- [X] T018 [P] [US1] Teste de integração da limpeza em `tests/FiscalDocuments.IntegrationTests/Messaging/OutboxCleanupTests.cs`: eventos enviados há mais que a retenção são apagados, os pendentes e os enviados dentro do prazo ficam, e dois Workers apagando ao mesmo tempo não falham; cobre FR-004
- [X] T019 [US1] Rodar os testes T015 a T018 e confirmar que falham, guardando a saída da falha em `specs/004-processamento-assincrono/evidencias/us1-vermelho.txt` (princípio II)

### Implementação da User Story 1

- [X] T020 [P] [US1] Criar os casos de uso `PublishPending` e `CleanSent` em `src/FiscalDocuments.Application/Outbox/` (depende de T010)
- [X] T021 [US1] Criar em `src/FiscalDocuments.Infrastructure/Persistence/` o `OutboxStore`, que seleciona o lote com `FOR UPDATE SKIP LOCKED` numa transação, marca os enviados e apaga os antigos, e registrá-lo (depende de T011)
- [X] T022 [US1] Criar em `src/FiscalDocuments.Infrastructure/Messaging/` a conexão com o RabbitMQ (laço de conexão na subida, recuperação automática ligada), a declaração da topologia de `contracts/mensageria.md` (inclusive o limite de entregas e o dead-letter da fila do resumo para a fila de erro) e o `RabbitMqEventPublisher` com confirmação e `mandatory`, e registrá-los (depende de T009, T010)
- [X] T023 [US1] Criar em `src/FiscalDocuments.Worker/` a configuração do outbox e da conexão, `OutboxPublisherService` e `OutboxCleanupService`, e ligá-los no `WorkerHost`, e aplicar as migrations pendentes na subida do Worker com o lock que a `Infrastructure` já tem, para os testes das histórias seguintes terem as tabelas (depende de T020, T021, T022)
- [X] T024 [US1] Rodar os testes T015 a T018 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 1 funcionam, cada uma de forma independente


---

## Phase 4: User Story 2 - Somar cada documento uma vez só no resumo diário (Priority: P1)

**Meta**: o consumidor soma cada evento uma vez só, em transação, sem perder soma em eventos simultâneos

**Teste independente**: publicar eventos de vários dias, tipos e UFs, repetir o mesmo evento e publicar muitos do mesmo dia ao mesmo tempo


### Testes da User Story 2 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "004/FR-###")]` para cada requisito que cobre.

- [X] T025 [P] [US2] Teste de unidade em `tests/FiscalDocuments.UnitTests/Messaging/AddToSummaryHandlerTests.cs` com portas falsas: documento novo soma e confirma, documento já somado não soma e confirma, falha do armazenamento chega ao chamador sem confirmar; cobre FR-006, FR-007, FR-008
- [X] T026 [P] [US2] Teste de integração do consumidor em `tests/FiscalDocuments.IntegrationTests/Messaging/SummaryConsumerTests.cs`: eventos de vários dias, tipos e UFs somam a quantidade e o valor exatos conforme `data-model.md` `Resumo do dia.document_count` e `Resumo do dia.total_amount`, o mesmo documento com identificadores de mensagem diferentes soma uma vez só, um valor grande não estoura o total, um documento excluído depois continua contado, e uma falha ao gravar a soma desfaz o registro do documento e o resumo e a mensagem é somada depois que a causa some; cobre FR-006, FR-007, FR-008, FR-010
- [X] T027 [P] [US2] Teste de integração de concorrência em `tests/FiscalDocuments.IntegrationTests/Messaging/ConcurrentSummaryTests.cs`: 10 eventos simultâneos do mesmo dia, tipo e UF, 20 repetições, soma final exata, e o mesmo evento entregue várias vezes soma uma vez só; cobre FR-009, SC-003, SC-004
- [X] T028 [US2] Rodar os testes T025 a T027 e confirmar que falham, guardando a saída da falha em `specs/004-processamento-assincrono/evidencias/us2-vermelho.txt` (princípio II)

### Implementação da User Story 2

- [X] T029 [P] [US2] Criar o comando `AddToSummary` em `src/FiscalDocuments.Application/Summaries/AddToSummary/` (depende de T010)
- [X] T030 [US2] Criar em `src/FiscalDocuments.Infrastructure/Persistence/` o `SummaryStore`: numa transação, registra o documento em `summarized_documents` com `ON CONFLICT DO NOTHING` e, se novo, soma em `daily_summaries` com `ON CONFLICT DO UPDATE` aritmético, conforme `data-model.md` `Documento já somado.document_id` e `Resumo do dia.total_amount` (depende de T011)
- [X] T031 [US2] Criar em `src/FiscalDocuments.Infrastructure/Messaging/` o consumidor da fila do resumo, com confirmação manual e `prefetch`, que valida o contrato, envia o comando e só confirma depois do commit; falha por ora devolve a mensagem à fila, e o tratamento chega na User Story 4 (depende de T029, T030, T022)
- [X] T032 [US2] Criar `SummaryConsumerService` em `src/FiscalDocuments.Worker/` e ligá-lo no `WorkerHost` (depende de T031)
- [X] T033 [US2] Rodar os testes T025 a T027 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 2 funcionam, cada uma de forma independente


---

## Phase 5: User Story 3 - Consultar o resumo diário (Priority: P2)

**Meta**: quem tem `documents:read` consulta o resumo de um dia

**Teste independente**: consultar um dia com documentos, um sem, uma data inválida e sem o escopo, e conferir o resumo de 200 documentos de ponta a ponta


### Testes da User Story 3 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "004/FR-###")]` para cada requisito que cobre.

- [X] T034 [P] [US3] Teste de unidade em `tests/FiscalDocuments.UnitTests/Messaging/GetSummaryHandlerTests.cs` com portas falsas: a data obrigatória e válida, o 400 por parâmetro sem o valor, o total do dia somando as linhas, a ordem por tipo e UF e o filtro opcional `issuerUf` (UF desconhecida é 400), conforme `data-model.md` `Consulta do resumo.date`; cobre FR-011, FR-012
- [X] T035 [P] [US3] Teste de integração do endpoint em `tests/FiscalDocuments.IntegrationTests/Summaries/SummaryEndpointTests.cs`: 200 com as linhas, `totalCount` e `totalAmount`, dia sem documentos com lista vazia e totais zero, data muito antiga ou muito futura, o filtro `issuerUf`, o maior valor suportado (26 inteiros e 2 decimais) exato no JSON, 400 para data ausente e fora do formato e para UF desconhecida sem citar o valor, 401, 403, `Cache-Control: private` e nenhum dado pessoal no corpo; cobre FR-011, FR-012
- [X] T036 [P] [US3] Teste de integração de ponta a ponta em `tests/FiscalDocuments.IntegrationTests/Messaging/EndToEndSummaryTests.cs`: 200 documentos enviados pela API, com o Worker rodando, entram todos no resumo, cada um uma vez, com quantidade e valor exatos por dia, tipo e UF; cobre FR-011, SC-001
- [X] T037 [US3] Rodar os testes T034 a T036 e confirmar que falham, guardando a saída da falha em `specs/004-processamento-assincrono/evidencias/us3-vermelho.txt` (princípio II)

### Implementação da User Story 3

- [X] T038 [P] [US3] Criar o caso de uso `GetSummary` em `src/FiscalDocuments.Application/Summaries/GetSummary/`, conforme `data-model.md` `Consulta do resumo.date` e `Consulta do resumo.issuerUf` (depende de T010)
- [X] T039 [US3] Criar `DaySummaryQueries` em `src/FiscalDocuments.Infrastructure/Persistence/`, com a leitura sem rastreamento do dia, e registrá-lo (depende de T011)
- [X] T040 [US3] Criar o `GET /api/summaries` em `src/FiscalDocuments.Api/Summaries/SummaryEndpoints.cs`, com o escopo de leitura, o 400 com `errors` por parâmetro, `Cache-Control: private` e a descrição no OpenAPI, e registrar o grupo (depende de T038, T039)
- [X] T041 [US3] Rodar os testes T034 a T036 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 3 funcionam, cada uma de forma independente


---

## Phase 6: User Story 4 - Tratar as falhas no consumo sem perder evento (Priority: P2)

**Meta**: falha passageira espera e volta, falha que não passa vai para a fila de erro, mensagem fora do contrato vai sem o corpo para a fila de rejeitadas, e nada de dado pessoal em fila ou log

**Teste independente**: forçar falhas passageiras e permanentes, publicar um catálogo de mensagens inválidas e varrer filas e logs


### Testes da User Story 4 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "004/FR-###")]` para cada requisito que cobre.

- [X] T042 [P] [US4] Teste de integração das falhas em `tests/FiscalDocuments.IntegrationTests/Messaging/ConsumerFailureTests.cs`: falha passageira espera e é somada uma vez só, falha permanente chega à fila de erro depois das esperas com o corpo original, `x-attempt` igual a quatro e só os cabeçalhos conhecidos, a original só é confirmada depois da cópia confirmada, e a original volta à fila se a cópia não tem rota; cobre FR-013, FR-014, FR-015, SC-006
- [X] T043 [P] [US4] Teste de integração das rejeitadas em `tests/FiscalDocuments.IntegrationTests/Messaging/RejectedMessageTests.cs`: um catálogo de pelo menos 10 mensagens fora do contrato chega à fila de rejeitadas sem o corpo, sem esperas, com `x-reject-reason` de código fechado, identificador e tipo gerados quando fora do formato e `x-rejected-at`, e nenhuma volta ao fluxo; cobre FR-016, FR-017, SC-007
- [X] T044 [P] [US4] Teste de integração da privacidade em `tests/FiscalDocuments.IntegrationTests/Messaging/WorkerPrivacyTests.cs`: depois de um fluxo completo com documentos de pessoa física, falhas e rejeições, nada do que o Worker publicou (esperas, erro e rejeitadas) nem nada do que ele registrou contém CPF, CNPJ, chave de acesso, nome, chave de cifra, URI de conexão ou corpo de mensagem rejeitada, e um cabeçalho estranho com um CPF, um identificador de mensagem que é um CPF e um tipo que é um nome nunca chegam às cópias; a fila de entrada, onde o teste injeta a mensagem inválida, fica fora da garantia; cobre FR-014, FR-017, FR-025, SC-008
- [X] T045 [P] [US4] Teste de integração da persistência das mensagens em `tests/FiscalDocuments.IntegrationTests/Messaging/MessageDurabilityTests.cs`: a mensagem que espera e a que está na fila de erro sobrevivem a parar e subir o Worker, mudar os tempos de espera na configuração não perde a que espera, dois Workers e uma queda entre a cópia e a confirmação da original somam uma vez só, e uma mensagem que estoura o limite de entregas da fila do resumo (limite baixo no teste, entregas sem confirmação provocadas pelo teste) chega à fila de erro com o corpo original, é devolvida pelo reprocessamento e soma uma vez só; cobre FR-026, FR-030, SC-003
- [X] T046 [P] [US4] Teste de unidade em `tests/FiscalDocuments.UnitTests/Messaging/DatabaseRetryTests.cs`: o `FiscalDocumentsDbContext` não repete por conta própria (a estratégia de execução não repete em falha), para só o consumo tentar de novo; cobre FR-020
- [X] T047 [US4] Rodar os testes T042 a T046 e confirmar que falham, guardando a saída da falha em `specs/004-processamento-assincrono/evidencias/us4-vermelho.txt` (princípio II)

### Implementação da User Story 4

- [X] T048 [US4] Trocar em `src/FiscalDocuments.Infrastructure/Messaging/` o devolver-à-fila do consumidor pelo tratamento do ADR 12: cópia para a espera *k* ou para a fila de erro com `x-attempt` e só os cabeçalhos conhecidos, rejeição sem corpo para a fila de rejeitadas, e a original só confirmada depois da confirmação da cópia sem retorno por falta de rota (depende de T009, T031)
- [X] T049 [US4] Registrar em log, com `LoggerMessage`, só identificadores, contadores, o código do motivo e durações no publicador e no consumidor, sem corpo de mensagem nem mensagem de exceção do processamento de evento, em `src/FiscalDocuments.Infrastructure/Messaging/` e `src/FiscalDocuments.Worker/` (depende de T048)
- [X] T050 [US4] Rodar os testes T042 a T046 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 4 funcionam, cada uma de forma independente


---

## Phase 7: User Story 5 - Reprocessar o que esgotou as tentativas (Priority: P2)

**Meta**: um modo do Worker devolve ao fluxo só as mensagens da fila de erro e termina

**Teste independente**: deixar mensagens válidas na fila de erro e rejeitadas na de rejeitadas, reprocessar e conferir quem voltou


### Testes da User Story 5 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "004/FR-###")]` para cada requisito que cobre.

- [X] T051 [P] [US5] Teste de integração do reprocessamento em `tests/FiscalDocuments.IntegrationTests/Messaging/ReprocessErrorsTests.cs`: com eventos válidos na fila de erro e mensagens na de rejeitadas, o modo `reprocess-errors` devolve os da fila de erro, termina e imprime só a quantidade, a de rejeitadas fica intacta, o resumo soma uma vez só e um evento já somado não muda o resumo, rodar de novo não faz nada, e cancelar no meio não perde nenhuma mensagem; cobre FR-018, FR-019, SC-003
- [X] T052 [US5] Rodar o teste T051 e confirmar que falha, guardando a saída da falha em `specs/004-processamento-assincrono/evidencias/us5-vermelho.txt` (princípio II)

### Implementação da User Story 5

- [X] T053 [US5] Criar em `src/FiscalDocuments.Infrastructure/Messaging/` o `ReprocessErrorsRunner`, que consome só a fila de erro, publica cada mensagem na exchange dos eventos sem `x-attempt`, com confirmação e `mandatory`, confirma a original depois e termina quando a fila esvazia (depende de T022)
- [X] T054 [US5] Tratar o argumento `reprocess-errors` em `src/FiscalDocuments.Worker/Program.cs` e `WorkerHost.cs`: o modo não publica o outbox nem consome o resumo, imprime só a quantidade devolvida e termina com código 0 (depende de T053)
- [X] T055 [US5] Rodar o teste T051 e confirmar que passa sem alterar nenhum deles

**Checkpoint**: as User Stories até a 5 funcionam, cada uma de forma independente


---

## Phase 8: User Story 6 - Subir, reconectar e informar a saúde do Worker (Priority: P2)

**Meta**: o Worker sobe sem o broker e volta sozinho, informa vivo e pronto, recusa configuração inválida e migra junto da API

**Teste independente**: subir o Worker sem o broker, reiniciar o broker, consultar a saúde com cada dependência fora, subir com configuração inválida e subir API e Worker juntos


### Testes da User Story 6 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "004/FR-###")]` para cada requisito que cobre.

- [X] T056 [P] [US6] Teste de unidade em `tests/FiscalDocuments.UnitTests/Messaging/WorkerSettingsValidatorTests.cs`: cada chave de `contracts/configuracao.md` ausente ou fora da regra falha com `Configuração inválida: <chave>: <regra>` sem o valor, os padrões valem, a lista de esperas precisa ser crescente, `Messaging:DeliveryLimit` de 2 a 1000, e a falta do broker não é configuração inválida; cobre FR-023
- [X] T057 [P] [US6] Teste de integração da saída de saúde em `tests/FiscalDocuments.IntegrationTests/Messaging/WorkerHealthTests.cs`: `/health/live` responde 200 mesmo com banco e broker fora, `/health/ready` responde 200 com tudo no ar e 503 em até 5 segundos com o banco fora ou com o broker fora, e o corpo traz só o estado em texto simples; cobre FR-022, SC-009
- [X] T058 [P] [US6] Teste de integração da subida em `tests/FiscalDocuments.IntegrationTests/Messaging/WorkerStartupTests.cs`: cada chave ausente ou inválida derruba a subida em até 10 segundos citando a chave e a regra, nunca o valor, inclusive a URI do broker; cobre FR-023
- [X] T059 [P] [US6] Teste de integração das quedas do broker em `tests/FiscalDocuments.IntegrationTests/Messaging/BrokerOutageTests.cs` com o contêiner dedicado: Worker subindo sem broker fica vivo e não pronto e, ligado o broker, conecta, publica os pendentes e consome em até 30 segundos; reiniciar o broker no meio retoma a publicação e o consumo sem perder evento; cobre FR-021, SC-005
- [X] T060 [P] [US6] Teste de integração em `tests/FiscalDocuments.IntegrationTests/Messaging/MigrationsTogetherTests.cs`: API e Worker subindo juntos sobre um banco vazio, 20 repetições, aplicam cada migration uma vez e nenhum falha; cobre FR-024
- [X] T061 [P] [US6] Teste de arquitetura em `tests/FiscalDocuments.ArchitectureTests/WorkerRulesTests.cs`: o Worker referencia só Application e Infrastructure, a Api e o Worker não se referenciam, e a Application e a Api continuam sem RabbitMQ; cobre FR-028
- [X] T062 [US6] Rodar os testes T056 a T061 e registrar em `specs/004-processamento-assincrono/evidencias/us6-vermelho.txt` quais falham e quais já passam, porque a conexão e a recuperação nasceram na User Story 1 (princípio II)

### Implementação da User Story 6

- [X] T063 [US6] Criar as opções do Worker e os validadores de `contracts/configuracao.md` em `src/FiscalDocuments.Infrastructure/Messaging/`, onde moram os serviços que as usam e onde os testes de unidade os alcançam, ligá-los na subida com a mensagem sem o valor, e usar as opções validadas nos serviços (depende de T023, T032)
- [X] T064 [US6] Criar a verificação de saúde do broker em `src/FiscalDocuments.Infrastructure/Messaging/`, ligar `/health/live` e `/health/ready` no `WorkerHost` na porta configurada (depende de T013, T022)
- [X] T065 [US6] Corrigir o que os testes T056 a T061 ainda apontarem na conexão e na recuperação, sem alterar nenhum deles; se nenhum falhar além do que T063 e T064 fecham, a tarefa fecha sem alteração
- [X] T066 [US6] Rodar os testes T056 a T061 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 6 funcionam, cada uma de forma independente


---

## Phase 9: Polish & Cross-Cutting Concerns (acabamento e itens transversais)

**Objetivo**: documentos e registros que acompanham a feature

- [X] T067 [P] Ratificar os ADRs 11 e 12 (status "Aceito", o 12 com o ajuste das duas filas de erro, dos cabeçalhos conhecidos e do motivo sem nome de campo) e a parte do Worker do ADR 20, em `docs/adr/`, e atualizar `docs/arquitetura.md` se a ratificação pedir
- [X] T068 [P] Atualizar o `ROADMAP.md` e a tabela de situação do `README.md`, e acrescentar ao `README.md` como subir e usar o Worker, a consulta do resumo com exemplo de requisição e resposta, e como reprocessar a fila de erro (FR-029)
- [X] T069 [P] Acrescentar a linha da 004 em `docs/estudo-de-caso/metricas.md` e as intervenções e prompts da feature em `docs/estudo-de-caso/`
- [X] T070 [P] Criar `specs/004-processamento-assincrono/verificacoes.txt` com a linha do FR-027 (o Worker e a Api estão na mesma solução), a do FR-029 (o README traz o Worker, o resumo e o reprocessamento) e a do SC-010 (a tabela de limites de `docs/arquitetura.md` tem o resumo e o `ROADMAP.md` põe a medição na 005)
- [X] T071 Executar a validação de `quickstart.md` passo a passo contra a API, o Worker, o PostgreSQL e o RabbitMQ reais e guardar as saídas e os tempos em `specs/004-processamento-assincrono/evidencias/quickstart.txt`

---

## Phase 10: Validation (validação final, fixa)

**Objetivo**: provar com a saída real dos comandos que a feature está pronta para o PR. Se o /speckit-converge acrescentar uma fase de Convergence, rode estas tarefas de novo depois dela.

- [X] T072 Rodar `dotnet build` e confirmar zero avisos e zero erros
- [X] T073 Rodar `dotnet test` e confirmar que todos os testes passam
- [X] T074 Rodar `dotnet run tools/rastreabilidade.cs -- --executar-verificacoes` e confirmar que todo FR das specs tem evidência (constitution, princípio II)
- [X] T075 Rodar `dotnet format --verify-no-changes` e confirmar que não há mudança
- [X] T076 Rodar `dotnet list package --vulnerable --include-transitive` e confirmar que não há pacote vulnerável
- [X] T077 Abrir o PR da feature em rascunho, colar na descrição as saídas reais de T072 a T076 e a lista de testes existentes alterados, marcar o PR como pronto para revisão e avisar a pessoa, que faz o merge (gate 3)

---

## Dependências e ordem de execução

### Dependências entre fases

- **Setup (Phase 1)**: sem dependências
- **Foundational (Phase 2)**: depende do Setup; BLOQUEIA todas as user stories
- **User Stories (Phase 3 a 8)**: dependem da fase Foundational
  - US1 vem primeiro: a conexão, a topologia e o publicador que as demais exercitam (T022)
  - US2 depende da conexão (T022) e altera o consumidor que a US4 troca
  - US3 depende da soma da US2 (T030) para o teste de ponta a ponta
  - US4 depende do consumidor da US2 (T031) e o substitui
  - US5 depende da conexão e da topologia da US1 (T022)
  - US6 depende de todas as outras, porque varre a subida, a saúde e as quedas
- **Polish (Phase 9)**: depende de todas as user stories
- **Validation (Phase 10)**: depende de todas as anteriores, inclusive Convergence

### Dependências entre user stories

- **US1 (P1)** e **US2 (P1)**: começam depois da Foundational; a US2 depois da US1
- **US3 (P2)**: depois da US2
- **US4 (P2)**: depois da US2; **US5 (P2)**: depois da US1
- **US6 (P2)**: depois das outras cinco

### Dentro de cada user story

- Os testes são escritos primeiro e DEVEM falhar antes da implementação
- Casos de uso e portas antes da persistência e da mensageria, e essas antes do Worker
- A história termina com os testes dela passando, sem nenhum teste alterado para passar

### Oportunidades de paralelismo

- Setup: T003 e T004 em paralelo
- Foundational: os testes T005 a T007 em paralelo; T009, T010 e T013 em paralelo
- Cada história: os testes de unidade e de integração em paralelo, e o caso de uso em paralelo com a persistência quando não tocam o mesmo arquivo
- Polish: T067 a T070 em paralelo

---

## Estratégia de implementação

### MVP primeiro (só as User Stories 1 e 2)

1. Concluir a Phase 1: Setup
2. Concluir a Phase 2: Foundational
3. Concluir as Phases 3 e 4: publicar e somar
4. PARAR e VALIDAR: enviar documentos, ligar o Worker e conferir o resumo no banco

### Entrega incremental

1. Setup + Foundational → base pronta
2. US1 e US2 → o evento sai e vira resumo (MVP)
3. US3 → a consulta do resumo
4. US4 → falhas, esperas, fila de erro e rejeitadas
5. US5 → o reprocessamento
6. US6 → subida, reconexão, saúde e migrations juntas
7. O PR abre em rascunho e só sai dele com as saídas reais dos comandos na descrição

---

## Notas

- Tarefas [P] = arquivos diferentes, sem dependências
- O rótulo [Story] liga a tarefa à user story, para rastreabilidade
- Confirme que os testes falham antes de implementar
- Não altere um teste existente para fazer a implementação passar; se o teste está errado, mude a spec primeiro
- Faça commit após cada tarefa ou grupo lógico, em português, com a atribuição de IA
- O merge do PR é da pessoa

---

## Phase 11: Convergence

- [X] T078 Acrescentar `src/FiscalDocuments.Worker/appsettings.Development.json` às isenções da verificação declarada `001/FR-013` em `specs/001-fundacao/verificacoes.txt`, porque o Worker tem a mesma credencial padrão do contêiner local que a arquitetura permite nesse arquivo e a verificação só isentava o da Api; sem isso a auditoria de rastreabilidade falha, per FR-027 e arquitetura: Segurança (partial)
