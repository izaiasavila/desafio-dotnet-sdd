---

description: "Lista de tarefas da feature 002-ingestao"
---

# Tarefas: Ingestão de documentos

**Entrada**: documentos de design em `/specs/002-ingestao/`

**Pré-requisitos**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Testes**: obrigatórios. Toda user story tem tarefas de teste, e elas vêm antes do código: escrever o teste, rodar e ver falhar, só então implementar. Cada tarefa de teste cita os FR e SC que cobre. Cada teste declara o requisito com o atributo NUnit `[Property("Requisito", "002/FR-012")]`, com o número da feature, um por requisito coberto. FR medido por carga leva o comentário `Requisito: NNN/FR-012` no script k6 (constitution, princípio II). Nesta feature não há FR medido por carga.

**Teste existente**: não altere um teste que já existe para fazer a implementação passar. Se o teste está errado, a spec muda primeiro, e o PR registra a mudança. Dois testes da 001 mudam nesta feature: os de migration (T015), porque o FR-029 acrescenta a segunda migration, e o do mapeamento de erros (T032), porque o ADR 5 ganha dois tipos de erro: isso entra na lista de testes alterados do PR, com esta justificativa.

**Organização**: as tarefas são agrupadas por user story, para que cada história seja implementada e testada de forma independente. Os componentes que todas as histórias usam (objetos de valor, cifra, HMAC e armazenamento) estão na fase Foundational.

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

Os projetos estão em `docs/arquitetura.md`, seção "Camadas", e os arquivos de cada um em `plan.md`, seção "Project Structure". Os testes de unidade ficam em `tests/FiscalDocuments.UnitTests/Documents/` e os de integração em `tests/FiscalDocuments.IntegrationTests/Documents/`.

## Phase 1: Setup (infraestrutura compartilhada)

**Objetivo**: apoio de teste que todas as histórias usam

- [X] T001 Criar `tests/Shared/XmlSamples.cs`, com construtores de XML de NF-e, CT-e e NFS-e válidos (chave de acesso com composição e dígito verificador calculados, CPF e CNPJ com dígito válido) e métodos que alteram um campo, para os testes montarem os casos inválidos, e ligá-lo aos projetos `tests/FiscalDocuments.UnitTests` e `tests/FiscalDocuments.IntegrationTests` por `Compile Include` com `Link`
- [X] T002 Fazer a `ApiFactory` em `tests/FiscalDocuments.IntegrationTests/Infrastructure/ApiFactory.cs` gerar, a cada execução, as chaves de cifra e de busca de teste e o limite de envios alto, e injetá-los na configuração, sem alterar os testes da 001 (depende de T001)

---

## Phase 2: Foundational (pré-requisitos que bloqueiam)

**Objetivo**: objetos de valor, entidade, cifra, HMAC, portas e armazenamento, de que todas as histórias dependem

**CRÍTICO**: nenhuma user story começa antes do fim desta fase

### Testes da fase (obrigatórios, antes do código)

- [X] T003 [P] Teste de unidade de `CpfCnpj` em `tests/FiscalDocuments.UnitTests/Documents/CpfCnpjTests.cs`: normalização sem pontuação, CNPJ alfanumérico em maiúsculas aceito e em minúsculas recusado, CPF de 11 dígitos, forma de exibição `***.456.789-**` e CNPJ em claro; cobre FR-013, FR-021, FR-023
- [X] T004 [P] Teste de unidade de `AccessKey` em `tests/FiscalDocuments.UnitTests/Documents/AccessKeyTests.cs`: formatos de 44 e de 50 posições, e a máscara nas posições 7 a 20 (NF-e e CT-e com CPF ou `000`) e 10 a 23 (NFS-e com `1` na posição 9), chave com CNPJ em claro; cobre FR-022
- [X] T005 [P] Teste de unidade de `Uf` e `Money` em `tests/FiscalDocuments.UnitTests/Documents/UfMoneyTests.cs`: as 27 UFs, `EX` só para participante, valor até 13 e 15 inteiros e duas casas; cobre FR-011, FR-013
- [X] T006 [P] Teste de unidade do protetor em `tests/FiscalDocuments.UnitTests/Documents/XmlProtectorTests.cs`: ida e volta byte a byte, nonce novo a cada gravação, conteúdo copiado para outro documento não decifra, adulteração falha, `KeyId` guardado e chave antiga ainda decifra; cobre FR-019, SC-005
- [X] T007 [P] Teste de unidade do HMAC em `tests/FiscalDocuments.UnitTests/Documents/IdentityHasherTests.cs`: mesmo valor gera o mesmo hash, rótulos diferentes geram hashes diferentes, outra chave gera outro hash; cobre FR-021, FR-023
- [X] T008 Rodar os testes T003 a T007 e confirmar que falham, guardando a saída da falha em `specs/002-ingestao/evidencias/fundacao-vermelho.txt` (princípio II)

### Implementação da fase

- [X] T009 [P] Criar `CpfCnpj`, `Uf`, `Money` e `AccessKey` em `src/FiscalDocuments.Domain/Documents/` conforme `data-model.md` `CpfCnpj.valor`, `AccessKey.valor`, `Uf.valor` e `Money.valor`
- [X] T010 [P] Criar `DocumentType`, `DocumentStatus` e a entidade `Document` em `src/FiscalDocuments.Domain/Documents/` conforme `data-model.md` `Documento.id`, `Documento.type`, `Documento.number`, `Documento.series`, `Documento.issued_at`, `Documento.issue_date`, `Documento.issuer_uf`, `Documento.total_amount`, `Documento.status` e `Documento.received_at`
- [X] T011 [P] Criar as portas em `src/FiscalDocuments.Application/Documents/Ports/`: leitor de XML com o documento lido e o erro, protetor de conteúdo, gerador do valor de busca, armazenamento e o corpo do evento `DocumentReceived`, conforme `data-model.md` `Evento a publicar.payload`
- [X] T012 [P] Criar as opções de chave, `AesGcmXmlProtector` e `HmacIdentityHasher` em `src/FiscalDocuments.Infrastructure/Security/` conforme `data-model.md` `Conteúdo cifrado.key_id`, `Conteúdo cifrado.nonce`, `Conteúdo cifrado.ciphertext`, `Conteúdo cifrado.tag`, `Documento.access_key_hash`, `Documento.issuer_document_hash` e `Documento.recipient_document_hash` (depende de T011)
- [X] T013 Criar as configurações do EF e acrescentar os conjuntos ao `FiscalDocumentsDbContext` em `src/FiscalDocuments.Infrastructure/Persistence/` para o documento, o conteúdo cifrado e o evento, conforme `data-model.md` `Documento.access_key`, `Documento.issuer_document`, `Documento.recipient_document`, `Documento.content_sha256`, `Conteúdo cifrado.document_id`, `Evento a publicar.id`, `Evento a publicar.type`, `Evento a publicar.payload`, `Evento a publicar.created_at` e `Evento a publicar.sent_at`, com o índice único `(type, access_key_hash)` (depende de T010)
- [X] T014 Gerar a migration `Ingestao` com `dotnet ef migrations add Ingestao --project src/FiscalDocuments.Infrastructure --startup-project src/FiscalDocuments.Api --output-dir Persistence/Migrations` e conferir as três tabelas e o índice (depende de T013)
- [X] T015 Atualizar os dois testes da 001 em `tests/FiscalDocuments.IntegrationTests/Persistence/MigrationTests.cs` para esperar as migrations `Fundacao` e `Ingestao`, em vez de uma só, porque o FR-029 acrescenta a segunda (T014); registrar a justificativa na lista de testes alterados do PR (depende de T014)
- [X] T016 Rodar os testes T003 a T007 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: base pronta; a implementação das user stories pode começar

---

## Phase 3: User Story 1 - Enviar um documento e tê-lo gravado uma vez só (Priority: P1) MVP

**Meta**: um cliente envia o XML, o sistema grava uma vez só, devolve o identificador e recusa conteúdo diferente com a mesma chave

**Teste independente**: enviar os três exemplos, reenviar o mesmo arquivo e enviar conteúdo diferente com a mesma chave

### Testes da User Story 1 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "002/FR-###")]` para cada requisito que cobre.

- [X] T017 [P] [US1] Teste de unidade do leitor em `tests/FiscalDocuments.UnitTests/Documents/FiscalXmlReaderTests.cs` com XMLs válidos: os três leiautes, os campos extraídos, participante ausente, estrangeiro e pessoa física, CNPJ alfanumérico, `dhProc` da NFS-e, emitente `emit` com `tpEmit` 2 ou 3, chave com dígito verificador errado e divergente do emitente aceitas, e XML sem `Signature`, sem protocolo e sem `versao` aceito; cobre FR-009, FR-013, FR-014, FR-015, FR-016, FR-017
- [X] T018 [P] [US1] Teste de unidade do caso de uso em `tests/FiscalDocuments.UnitTests/Documents/ReceiveDocumentHandlerTests.cs` com portas falsas: documento novo, mesmo conteúdo, conteúdo diferente, disputa perdida (o armazenamento recusa por duplicidade e a procura de novo decide), e nada gravado nos erros; cobre FR-004, FR-005, FR-006, FR-007
- [X] T019 [P] [US1] Teste de integração do envio em `tests/FiscalDocuments.IntegrationTests/Documents/DocumentUploadTests.cs`: 201 com `Location` e corpo dos três tipos, 200 no reenvio com o mesmo id, 409 com conteúdo diferente, 401 sem token, 403 sem o escopo, e as colunas gravadas conferidas contra o XML (`data-model.md` `Documento.number`, `Documento.series`, `Documento.issuer_uf`, `Documento.total_amount`, `Documento.status`); cobre FR-001, FR-002, FR-003, FR-004, FR-005, FR-006, FR-020, SC-001
- [X] T020 [P] [US1] Teste de integração de concorrência em `tests/FiscalDocuments.IntegrationTests/Documents/ConcurrentUploadTests.cs`: 10 envios simultâneos do mesmo arquivo novo, repetidos 20 vezes, deixam um documento e um conteúdo, e cada envio recebe 201 ou 200 com o mesmo id; cobre FR-007, SC-002
- [X] T021 [P] [US1] Teste de integração de atomicidade em `tests/FiscalDocuments.IntegrationTests/Documents/AtomicityTests.cs`: uma restrição `CHECK` que sempre falha em `document_contents` faz o envio responder 500 sem detalhe e não deixa documento nem conteúdo; cobre FR-008, SC-009
- [X] T022 [US1] Rodar os testes T017 a T021 e confirmar que falham, guardando a saída da falha em `specs/002-ingestao/evidencias/us1-vermelho.txt` (princípio II)

### Implementação da User Story 1

- [X] T023 [US1] Criar o leitor `FiscalXmlReader` em `src/FiscalDocuments.Infrastructure/Xml/`, que lê os três leiautes pelos caminhos de `docs/arquitetura.md`, seção "Regras fiscais", com a leitura sem DTD e sem resolução externa, conforme `data-model.md` `Documento.number` e `Documento.series`
- [X] T024 [P] [US1] Criar o comando, o handler e o resultado de `ReceiveDocument` em `src/FiscalDocuments.Application/Documents/ReceiveDocument/`, que lê, procura a chave, grava e decide 201, 200 ou 409, conforme `data-model.md` `Documento.access_key_hash` e `Documento.content_sha256` (depende de T011)
- [X] T025 [US1] Criar `DocumentStore` em `src/FiscalDocuments.Infrastructure/Persistence/`, que grava documento e conteúdo num só `SaveChanges` e traduz a violação do índice único (`23505`) em "duplicado" (depende de T013, T014)
- [X] T026 [US1] Criar `DocumentEndpoints` em `src/FiscalDocuments.Api/Documents/` com `POST /api/documents` (campo `file`, escopo de escrita, `201 Created` com `Location`), registrar os serviços da feature e ligar tudo em `src/FiscalDocuments.Api/Program.cs` (depende de T023, T024, T025)
- [X] T027 [US1] Rodar os testes T017 a T021 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: a User Story 1 funciona e é testável de forma independente

---

## Phase 4: User Story 2 - Recusar com clareza o que não é aceito (Priority: P1)

**Meta**: cada envio errado recebe o status certo e o motivo, e nada é gravado

**Teste independente**: enviar um catálogo de arquivos inválidos e conferir status e motivo

### Testes da User Story 2 (obrigatórios, antes do código)

- [X] T028 [P] [US2] Teste de unidade do catálogo de XMLs inválidos em `tests/FiscalDocuments.UnitTests/Documents/FiscalXmlReaderInvalidTests.cs` com pelo menos 20 casos, um por situação de recusa: mal formado, DTD, entidade externa, raiz desconhecida, evento fiscal, CT-e OS, modelo 65, campo ausente, série, número, data sem fuso, com `Z`, com fração, valor com três casas, valor com zero à esquerda, valor acima do limite, UF desconhecida, UF `EX` no emitente, CNPJ minúsculo, CPF mal formado, chave mal formada, e o `code` esperado de cada um; cobre FR-010, FR-011, FR-012, FR-013, SC-003
- [X] T029 [P] [US2] Teste de integração dos erros do envio em `tests/FiscalDocuments.IntegrationTests/Documents/UploadErrorsTests.cs`: 413 acima de 1 MiB e 200 ou 201 com exatamente 1 MiB, 415 sem multipart, 400 sem o campo `file`, com o campo vazio e com mais de um, 422 do catálogo pelo endpoint com o `code` e sem valor no `detail`, nada gravado, e o tipo de conteúdo da parte `file` não conferido; cobre FR-010, FR-011, FR-012, FR-018, SC-003
- [X] T030 [US2] Rodar os testes T028 e T029 e confirmar que falham, guardando a saída da falha em `specs/002-ingestao/evidencias/us2-vermelho.txt` (princípio II)

### Implementação da User Story 2

- [X] T031 [US2] Acrescentar `PayloadTooLarge` e `UnsupportedMediaType` ao `ErrorType` em `src/FiscalDocuments.Application/Results/ErrorType.cs` e as linhas 413 e 415 ao mapeamento em `src/FiscalDocuments.Api/Errors/ResultHttpMapping.cs`
- [X] T032 [US2] Atualizar o teste da 001 `tests/FiscalDocuments.UnitTests/Errors/ResultHttpMappingTests.cs` com as linhas 413 e 415 da tabela esperada, porque o ADR 5 ganhou os dois tipos (T031); registrar a justificativa na lista de testes alterados do PR (depende de T031)
- [X] T033 [US2] Acrescentar à leitura em `src/FiscalDocuments.Infrastructure/Xml/FiscalXmlReader.cs` as validações e os códigos `xml.*` de `contracts/http.md`, parando no primeiro problema e citando o caminho do campo sem o valor, conforme `data-model.md` `CpfCnpj.valor`, `Uf.valor`, `Money.valor`, `Documento.number` e `Documento.series`
- [X] T034 [US2] Tratar na leitura do pedido em `src/FiscalDocuments.Api/Documents/DocumentEndpoints.cs` o 415, os três casos de 400 e o 413, com o limite do corpo de 1 MiB mais 64 KiB, e fazer o `GlobalExceptionHandler` em `src/FiscalDocuments.Api/Errors/GlobalExceptionHandler.cs` converter `BadHttpRequestException` para ProblemDetails com o status dela, sem detalhe interno
- [X] T035 [US2] Rodar os testes T028 e T029 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories 1 e 2 funcionam, cada uma de forma independente

---

## Phase 5: User Story 3 - Dados pessoais protegidos desde a gravação (Priority: P2)

**Meta**: provar que nada de CPF, XML ou chave sai em claro do que é gravado nem do que é registrado em log

**Teste independente**: enviar os exemplos com pessoa física, inspecionar o gravado e os logs, e procurar o CPF

### Testes da User Story 3 (obrigatórios, antes do código)

- [X] T036 [P] [US3] Teste de integração de proteção em `tests/FiscalDocuments.IntegrationTests/Documents/DataProtectionTests.cs`: nenhuma coluna das três tabelas contém o CPF (varredura de tudo como texto), o XML cifrado decifra idêntico ao enviado pela chave de `key_id`, o conteúdo copiado para outro documento não decifra, a chave com CPF vai mascarada no banco e na resposta e a com CNPJ em claro, e CPF e CNPJ com e sem pontuação geram o mesmo valor de busca; cobre FR-019, FR-021, FR-022, FR-023, SC-004, SC-005
- [X] T037 [P] [US3] Teste de integração de privacidade em `tests/FiscalDocuments.IntegrationTests/Documents/LogPrivacyTests.cs`: capturando todos os logs, nenhum envio aceito, recusado, reenviado ou com falha injetada deixa XML, chave de acesso, CPF, CNPJ, nome ou chave de cifra em log ou em corpo de erro; cobre FR-028
- [X] T038 [US3] Rodar os testes T036 e T037 e registrar em `specs/002-ingestao/evidencias/us3-vermelho.txt` quais falham e quais já passam, porque a proteção nasceu na fase Foundational e na US1 (princípio II)

### Implementação da User Story 3

- [X] T039 [US3] Corrigir o que os testes T036 e T037 apontarem em `src/FiscalDocuments.Application/Documents/ReceiveDocument/` e `src/FiscalDocuments.Infrastructure/`, sem acrescentar log que a spec não pede. Se nenhum teste falhar, a tarefa fecha sem alteração, e a saída da T038 é o registro
- [X] T040 [US3] Rodar os testes T036 e T037 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories 1 a 3 funcionam, cada uma de forma independente

---

## Phase 6: User Story 4 - O evento fica pronto para sair com o documento (Priority: P2)

**Meta**: cada documento gravado guarda um evento, na mesma transação, sem dado pessoal

**Teste independente**: enviar documentos e conferir um evento por documento, com os cinco campos e nenhum a mais

### Testes da User Story 4 (obrigatórios, antes do código)

- [X] T041 [P] [US4] Teste de unidade do corpo do evento em `tests/FiscalDocuments.UnitTests/Documents/DocumentReceivedEventTests.cs`: os cinco campos exatos, nenhum a mais, `issueDate` em `yyyy-MM-dd` e valor numérico; cobre FR-024
- [X] T042 [P] [US4] Teste de integração do evento em `tests/FiscalDocuments.IntegrationTests/Documents/OutboxEventTests.cs`: um evento por documento gravado com `sent_at` nulo, a data local da emissão e não a de UTC, nenhum evento para envio recusado ou reenviado, nenhum dado pessoal no corpo de um documento de pessoa física, e uma restrição `CHECK` que falha em `outbox_messages` não deixa documento nem conteúdo; cobre FR-008, FR-017, FR-024, FR-025, SC-006, SC-009
- [X] T043 [US4] Rodar os testes T041 e T042 e confirmar que falham, guardando a saída da falha em `specs/002-ingestao/evidencias/us4-vermelho.txt` (princípio II)

### Implementação da User Story 4

- [X] T044 [US4] Criar o corpo do evento e a entrada do outbox no handler `src/FiscalDocuments.Application/Documents/ReceiveDocument/` e gravá-la, com o documento e o conteúdo, no mesmo `SaveChanges` de `src/FiscalDocuments.Infrastructure/Persistence/DocumentStore.cs`, conforme `data-model.md` `Evento a publicar.payload`, `Evento a publicar.type` e `Evento a publicar.created_at`
- [X] T045 [US4] Rodar os testes T041 e T042 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories 1 a 4 funcionam, cada uma de forma independente

---

## Phase 7: User Story 5 - Limite de envios por cliente (Priority: P2)

**Meta**: um cliente que passa do limite recebe 429, e os outros seguem

**Teste independente**: enviar mais que o limite com um cliente e conferir o 429 e que outro cliente é atendido

### Testes da User Story 5 (obrigatórios, antes do código)

- [X] T046 [P] [US5] Teste de unidade do validador do limite em `tests/FiscalDocuments.UnitTests/Documents/RateLimitSettingsValidatorTests.cs`: zero, negativo e ausente falham nomeando `RateLimiting:UploadsPerMinute`, e o padrão é 100; cobre FR-026, FR-027
- [X] T047 [P] [US5] Teste de integração do limite em `tests/FiscalDocuments.IntegrationTests/Documents/UploadRateLimitTests.cs`: com limite 3, o quarto envio do cliente responde 429 em ProblemDetails com `code` `envio.limite_excedido` e `Retry-After`, outro cliente é atendido, o cliente volta a ser atendido na janela seguinte (janela curta só no teste), um envio recusado por conteúdo conta, 401 e 403 não contam, token sem `sub` usa uma partição única, e consulta não tem limite; cobre FR-026, SC-007
- [X] T048 [US5] Rodar os testes T046 e T047 e confirmar que falham, guardando a saída da falha em `specs/002-ingestao/evidencias/us5-vermelho.txt` (princípio II)

### Implementação da User Story 5

- [X] T049 [P] [US5] Criar as opções e o validador do limite em `src/FiscalDocuments.Api/Configuration/RateLimitSettings.cs` e `RateLimitSettingsValidator.cs`, com `RateLimiting:UploadsPerMinute` em `src/FiscalDocuments.Api/appsettings.json` com o valor 100
- [X] T050 [US5] Criar `UploadRateLimiting` em `src/FiscalDocuments.Api/RateLimiting/`: janela fixa por `sub` (opção interna `UploadRateLimitOptions.Window`, padrão de um minuto, só os testes a alteram), partição única sem `sub`, fila zero, e rejeição que escreve o ProblemDetails 429 com `Retry-After`; ligar depois da autorização em `src/FiscalDocuments.Api/Program.cs` e no endpoint de envio (depende de T049)
- [X] T051 [US5] Rodar os testes T046 e T047 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories 1 a 5 funcionam, cada uma de forma independente

---

## Phase 8: User Story 6 - Operar e desenvolver com segurança (Priority: P3)

**Meta**: a API não sobe sem as chaves, a migration cria o armazenamento, e há três exemplos de XML válidos

**Teste independente**: subir a API sem cada chave e ver a recusa, e enviar os exemplos e ver o 201

### Testes da User Story 6 (obrigatórios, antes do código)

- [X] T052 [P] [US6] Teste de unidade do validador das chaves em `tests/FiscalDocuments.UnitTests/Documents/EncryptionSettingsValidatorTests.cs`: lista vazia, chave que não é Base64, chave com tamanho diferente de 32 bytes, chave ativa ausente ou fora da lista, chave de busca ausente ou de tamanho errado, e a mensagem cita a chave e nunca o valor; cobre FR-027, FR-028
- [X] T053 [P] [US6] Teste de integração da subida em `tests/FiscalDocuments.IntegrationTests/Documents/EncryptionStartupTests.cs`: para cada chave ausente ou inválida a criação do host falha em até 10 segundos nomeando a chave e sem o valor; cobre FR-027, SC-008
- [X] T054 [P] [US6] Teste de integração da migration em `tests/FiscalDocuments.IntegrationTests/Documents/IngestionMigrationTests.cs`: banco vazio ganha as três tabelas e o índice único, o histórico lista `Ingestao` uma vez, e uma segunda subida não altera nada; cobre FR-029
- [X] T055 [P] [US6] Teste dos exemplos em `tests/FiscalDocuments.IntegrationTests/Documents/ExampleFilesTests.cs`: `docs/exemplos/nfe.xml`, `cte.xml` e `nfse.xml` são aceitos com 201, a chave de cada um tem composição e dígito verificador corretos, todo CPF e CNPJ tem dígito válido, há pessoa física em ao menos um, e a NFS-e tem `dhProc` em dia diferente do `dhEmi` da DPS, e o reenvio de cada exemplo responde 200; cobre FR-030, SC-001
- [X] T056 [US6] Rodar os testes T052 a T055 e confirmar que falham, guardando a saída da falha em `specs/002-ingestao/evidencias/us6-vermelho.txt` (princípio II)

### Implementação da User Story 6

- [X] T057 [P] [US6] Criar o validador das chaves em `src/FiscalDocuments.Api/Configuration/EncryptionSettingsValidator.cs` e ligá-lo a `ValidateFiscalConfiguration` em `src/FiscalDocuments.Api/Configuration/ConfigurationExtensions.cs`, com a mensagem `Configuração inválida: <chave>: <regra>` de `contracts/configuracao.md`
- [X] T058 [P] [US6] Criar `docs/exemplos/nfe.xml`, `docs/exemplos/cte.xml` e `docs/exemplos/nfse.xml`, fictícios, com as chaves e os dígitos calculados por `tests/Shared/XmlSamples.cs`, ao menos uma pessoa física e a NFS-e com `dhProc` em outro dia que o `dhEmi` da DPS
- [X] T059 [P] [US6] Acrescentar ao `README.md` os comandos do `user-secrets` para as três chaves, o aviso de backup das chaves, o envio dos exemplos e o passo da migration, conforme `contracts/configuracao.md`
- [X] T060 [US6] Criar `specs/002-ingestao/verificacoes.txt` com a linha do FR-028 (varredura do repositório por segredo, ignorando as credenciais dos contêineres locais) e a do FR-031 (os ADRs 6 e 17 constam como Aceito)
- [X] T061 [US6] Rodar os testes T052 a T055 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: todas as user stories funcionam de forma independente

---

## Phase 9: Polish & Cross-Cutting Concerns (acabamento e itens transversais)

**Objetivo**: documentos e registros que acompanham a feature

- [X] T062 [P] Ratificar os ADRs 6 e 17 (status "Aceito" e os ajustes da seção Descobertas do plano) e acrescentar o 413 e o 415 à tabela do ADR 5, em `docs/adr/`
- [X] T063 [P] Mover "alterado em, excluído em e versão" para a 003 na tabela "Dados guardados" de `docs/arquitetura.md`, conforme a seção Descobertas do plano
- [X] T064 [P] Atualizar o `ROADMAP.md` (situação da 002) e o `README.md` (tabela de situação)
- [X] T065 [P] Acrescentar a linha da 002 em `docs/estudo-de-caso/metricas.md` e as intervenções e prompts da feature em `docs/estudo-de-caso/`
- [X] T066 Executar a validação de `quickstart.md` passo a passo e guardar as saídas e os tempos em `specs/002-ingestao/evidencias/quickstart.txt`

---

## Phase 10: Validation (validação final, fixa)

**Objetivo**: provar com a saída real dos comandos que a feature está pronta para o PR. Se o /speckit-converge acrescentar uma fase de Convergence, rode estas tarefas de novo depois dela.

- [X] T067 Rodar `dotnet build` e confirmar zero avisos e zero erros
- [X] T068 Rodar `dotnet test` e confirmar que todos os testes passam
- [X] T069 Rodar `dotnet run tools/rastreabilidade.cs -- --executar-verificacoes` e confirmar que todo FR das specs tem evidência (constitution, princípio II)
- [X] T070 Rodar `dotnet format --verify-no-changes` e confirmar que não há mudança
- [X] T071 Rodar `dotnet list package --vulnerable --include-transitive` e confirmar que não há pacote vulnerável
- [X] T072 Abrir o PR da feature em rascunho, colar na descrição as saídas reais de T067 a T071 e a lista de testes existentes alterados, marcar o PR como pronto para revisão e avisar a pessoa, que faz o merge (gate 3)

---

## Dependências e ordem de execução

### Dependências entre fases

- **Setup (Phase 1)**: sem dependências
- **Foundational (Phase 2)**: depende do Setup; BLOQUEIA todas as user stories
- **User Stories (Phase 3 a 8)**: dependem da fase Foundational
  - US1 vem primeiro: o endpoint e o caso de uso que as demais exercitam
  - US2 depende do leitor e do endpoint da US1 (T023, T026)
  - US3 e US4 dependem do caso de uso da US1 (T024, T025); a US4 altera o mesmo handler e o mesmo `DocumentStore`, então vem depois da US3
  - US5 depende do endpoint da US1 (T026) e altera o `Program.cs`
  - US6 depende da fase Foundational e das chaves da US1; os exemplos (T058) dependem do leitor
- **Polish (Phase 9)**: depende de todas as user stories
- **Validation (Phase 10)**: depende de todas as anteriores, inclusive Convergence

### Dependências entre user stories

- **US1 (P1)**: começa depois da Foundational
- **US2 (P1)**: depende da US1
- **US3 (P2)**, **US4 (P2)**: dependem da US1; US4 depois da US3
- **US5 (P2)**: depende da US1
- **US6 (P3)**: independente na maior parte; T058 depende de T023

### Dentro de cada user story

- Os testes são escritos primeiro e DEVEM falhar antes da implementação
- Objetos de valor e portas antes do leitor e do handler, e esses antes do endpoint
- A história termina com os testes dela passando, sem nenhum teste alterado para passar

### Oportunidades de paralelismo

- Foundational: os testes T003 a T007 em paralelo; T009 a T012 em paralelo
- US1: os testes T017 a T021 em paralelo; T023 e T024 em paralelo
- US2: T028 e T029 em paralelo
- US3: T036 e T037 em paralelo; US5 e US6 podem andar em paralelo com US3 e US4, que tocam em arquivos diferentes, exceto o `Program.cs`
- US6: os testes T052 a T055 em paralelo; T057 a T059 em paralelo
- Polish: T062 a T065 em paralelo

---

## Estratégia de implementação

### MVP primeiro (só a User Story 1)

1. Concluir a Phase 1: Setup
2. Concluir a Phase 2: Foundational
3. Concluir a Phase 3: User Story 1
4. PARAR e VALIDAR: enviar os exemplos pela API e conferir o 201, o 200 e o 409

### Entrega incremental

1. Setup + Foundational → base pronta
2. US1 → testar → MVP
3. US2 → as recusas
4. US3 → a prova da proteção
5. US4 → o evento
6. US5 → o limite
7. US6 → a operação e os exemplos
8. O PR abre em rascunho e só sai dele com as saídas reais dos comandos na descrição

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

- [X] T073 Acrescentar ao FR-018 de `specs/002-ingestao/spec.md` o 400 de corpo multipart quebrado (`envio.multipart_invalido`), que o código, o contrato `contracts/http.md` e o teste `Multipart_quebrado_responde_400_e_nao_500` já tratam, mas a spec não cita per FR-018 (partial)
- [X] T074 Remover o valor `Reviewed` de `DocumentStatus` em `src/FiscalDocuments.Domain/Documents/DocumentStatus.cs`, que nenhum requisito, plano ou tarefa da 002 usa (o modelo de dados só grava `Received`), per data-model `Documento.status` (unrequested)
