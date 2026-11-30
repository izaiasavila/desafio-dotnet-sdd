---

description: "Lista de tarefas da feature 003-gerenciamento"
---

# Tarefas: Gerenciamento de documentos

**Entrada**: documentos de design em `/specs/003-gerenciamento/`

**Pré-requisitos**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Testes**: obrigatórios. Toda user story tem tarefas de teste, e elas vêm antes do código: escrever o teste, rodar e ver falhar, só então implementar. Cada tarefa de teste cita os FR e SC que cobre. Cada teste declara o requisito com o atributo NUnit `[Property("Requisito", "003/FR-012")]`, com o número da feature, um por requisito coberto. Requisito que não cabe num teste automatizado fica em `verificacoes.txt` (tarefa T061).

**Teste existente**: não altere um teste que já existe para fazer a implementação passar. Se o teste está errado, a spec muda primeiro, e o PR registra a mudança. Dois testes anteriores mudam nesta feature: os de migration da 001 e da 002 (T009), porque o FR-019 acrescenta a terceira migration: isso entra na lista de testes alterados do PR, com esta justificativa.

**Organização**: as tarefas são agrupadas por user story, para que cada história seja implementada e testada de forma independente. Os componentes que todas as histórias usam (regra da transição, formato da chave, portas, colunas novas e migration) estão na fase Foundational.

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

- [X] T001 Acrescentar a `tests/FiscalDocuments.IntegrationTests/Documents/DocumentsApiTestBase.cs` os métodos para `GET`, `PATCH` e `DELETE` com token e cabeçalhos, e criar `tests/FiscalDocuments.IntegrationTests/Documents/CatalogSeed.cs`, que envia pela API um conjunto de pelo menos 30 documentos de três tipos, várias UFs, datas locais, participantes pessoa física e jurídica e sem participante, e devolve o que enviou, e fazer a `ApiFactory` em `tests/FiscalDocuments.IntegrationTests/Infrastructure/ApiFactory.cs` aceitar um conjunto próprio de chaves de cifra, para simular a chave que saiu da configuração, sem alterar nenhum teste existente

---

## Phase 2: Foundational (pré-requisitos que bloqueiam)

**Objetivo**: regra da transição, formato da chave, portas, colunas novas e migration, de que todas as histórias dependem

**CRÍTICO**: nenhuma user story começa antes do fim desta fase


### Testes da fase (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "003/FR-###")]` para cada requisito que cobre.

- [X] T002 [P] Teste de unidade da transição de status em `tests/FiscalDocuments.UnitTests/Documents/DocumentStatusTransitionTests.cs`: só `Received` para `Reviewed` é aceita, repetir `Reviewed` e voltar para `Received` são recusados; cobre FR-011
- [X] T003 [P] Teste de unidade do formato da chave para filtro em `tests/FiscalDocuments.UnitTests/Documents/AccessKeyFormatTests.cs`: 44 e 50 posições aceitas sem prefixo, tamanho errado, prefixo `NFe` e letras minúsculas recusados; cobre FR-006
- [X] T004 [P] Teste de unidade da validação dos filtros em `tests/FiscalDocuments.UnitTests/Documents/ListDocumentsQueryTests.cs`: padrões de `page` e `pageSize`, limites (`page` de 1 a 1.000.000, `pageSize` de 1 a 100), tipo e UF desconhecidos, datas inválidas, período invertido, CPF, CNPJ e chave mal formados, e a mensagem por parâmetro sem o valor; cobre FR-005, FR-006
- [X] T005 Rodar os testes T002 a T004 e confirmar que falham, guardando a saída da falha em `specs/003-gerenciamento/evidencias/fundacao-vermelho.txt` (princípio II)

### Implementação da fase

- [X] T006 [P] Acrescentar `Reviewed` a `DocumentStatus`, criar a regra da transição em `src/FiscalDocuments.Domain/Documents/` e `AccessKey.IsValidFormat` em `AccessKey.cs`, conforme `data-model.md` `Documento.status`
- [X] T007 [P] Criar em `src/FiscalDocuments.Application/Documents/Ports/` as portas `IDocumentQueries` (lista, detalhe e conteúdo cifrado) e `IDocumentCommands` (alterar e excluir), os DTOs de leitura e a consulta com seus parâmetros, conforme `data-model.md` `Consulta.page`, `Consulta.pageSize`, `Consulta.type`, `Consulta.issuerUf`, `Consulta.issueDateFrom`, `Consulta.issueDateTo`, `Consulta.issuer`, `Consulta.recipient` e `Consulta.accessKey`, e acrescentar `IsDeleted` (padrão `false`) a `ExistingDocument`
- [X] T008 Acrescentar `updated_at`, `deleted_at` e o `xmin` como token de concorrência a `DocumentRow` e à configuração do EF, e gerar a migration `Gerenciamento` com `dotnet ef migrations add Gerenciamento --project src/FiscalDocuments.Infrastructure --startup-project src/FiscalDocuments.Api --output-dir Persistence/Migrations`, conferindo os cinco índices, conforme `data-model.md` `Documento.updated_at`, `Documento.deleted_at` e `Documento.xmin`
- [X] T009 Atualizar os dois testes anteriores que contam as migrations, `tests/FiscalDocuments.IntegrationTests/Persistence/MigrationTests.cs` (001) e `tests/FiscalDocuments.IntegrationTests/Documents/IngestionMigrationTests.cs` (002), para esperar `Fundacao`, `Ingestao` e `Gerenciamento`, porque o FR-019 acrescenta a terceira migration (depende de T008); registrar a justificativa na lista de testes alterados do PR
- [X] T010 Rodar os testes T002 a T004 e os de migration e confirmar que passam sem alterar nenhum deles (exceto os de T009)

---

## Phase 3: User Story 1 - Listar documentos com filtros e paginação (Priority: P1)

**Meta**: um cliente com `documents:read` lista, filtra e pagina, e só vê CPF e chave mascarados

**Teste independente**: gravar o catálogo e conferir cada filtro, a ordem, as páginas e os totais


### Testes da User Story 1 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "003/FR-###")]` para cada requisito que cobre.

- [X] T011 [P] [US1] Teste de unidade do caso de uso em `tests/FiscalDocuments.UnitTests/Documents/ListDocumentsHandlerTests.cs` com portas falsas: CPF e CNPJ viram valor de busca com a normalização da gravação, a chave vira o hash, o valor do filtro nunca vai para o erro, e a consulta inválida não chega ao armazenamento; cobre FR-002, FR-004, FR-006
- [X] T012 [P] [US1] Teste de integração da lista em `tests/FiscalDocuments.IntegrationTests/Documents/DocumentListTests.cs`: cada filtro sozinho e combinado sobre o catálogo, ordem por emissão decrescente com desempate, página, tamanho e totais, página além da última, período pela data local (22h30 de 10/05 com `-03:00`), filtro do emitente que não acha o segundo participante, excluído fora da lista, 400 por parâmetro sem o valor, `Cache-Control: private`, e CPF e chave mascarados; cobre FR-001, FR-002, FR-003, FR-004, FR-005, FR-006, FR-007, FR-026, SC-001
- [X] T013 [US1] Rodar os testes T011 e T012 e confirmar que falham, guardando a saída da falha em `specs/003-gerenciamento/evidencias/us1-vermelho.txt` (princípio II)

### Implementação da User Story 1

- [X] T014 [P] [US1] Criar o caso de uso `ListDocuments` em `src/FiscalDocuments.Application/Documents/ListDocuments/`, com a validação dos filtros por parâmetro, a normalização para valor de busca e a página de resultado, conforme `data-model.md` `Consulta.page`, `Consulta.pageSize`, `Consulta.issuer`, `Consulta.recipient` e `Consulta.accessKey` (depende de T006, T007)
- [X] T015 [US1] Criar `DocumentQueries.ListAsync` em `src/FiscalDocuments.Infrastructure/Persistence/`, com o `WHERE` dos filtros, a ordem fixa, a projeção sem rastreamento e a consulta do total, e registrá-lo na injeção de dependência (depende de T008)
- [X] T016 [US1] Criar o `GET /api/documents` em `src/FiscalDocuments.Api/Documents/DocumentEndpoints.cs`, com o escopo de leitura, a leitura dos parâmetros, o 400 com `errors` por parâmetro e `Cache-Control: private` (depende de T014, T015)
- [X] T017 [US1] Rodar os testes T011 e T012 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 1 funcionam, cada uma de forma independente


---

## Phase 4: User Story 2 - Ver o detalhe de um documento (Priority: P1)

**Meta**: um cliente com `documents:read` abre um documento, com `ETag`, e o `Location` do 201 passa a funcionar

**Teste independente**: abrir um documento de cada tipo, um inexistente, um excluído e um de pessoa física


### Testes da User Story 2 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "003/FR-###")]` para cada requisito que cobre.

- [X] T018 [P] [US2] Teste de unidade em `tests/FiscalDocuments.UnitTests/Documents/GetDocumentHandlerTests.cs` com portas falsas: encontrado, inexistente (404) e excluído (410); cobre FR-008
- [X] T019 [P] [US2] Teste de integração do detalhe em `tests/FiscalDocuments.IntegrationTests/Documents/DocumentDetailTests.cs`: 200 com o `ETag`, `updatedAt` nulo, CPF e chave mascarados, 404 para inexistente e para identificador inválido, 410 para excluído, `Cache-Control: private`, e o `Location` do 201 do `POST` seguido devolve 200; cobre FR-007, FR-008, FR-023, FR-026
- [X] T020 [US2] Rodar os testes T018 e T019 e confirmar que falham, guardando a saída da falha em `specs/003-gerenciamento/evidencias/us2-vermelho.txt` (princípio II)

### Implementação da User Story 2

- [X] T021 [P] [US2] Criar o caso de uso `GetDocument` em `src/FiscalDocuments.Application/Documents/GetDocument/` (depende de T007)
- [X] T022 [US2] Criar `DocumentQueries.FindAsync` em `src/FiscalDocuments.Infrastructure/Persistence/`, devolvendo o detalhe e a versão lida do `xmin` (depende de T015)
- [X] T023 [US2] Criar o `GET /api/documents/{id}` em `DocumentEndpoints.cs`, com o `ETag` forte entre aspas, o 404 e o 410 em ProblemDetails e `Cache-Control: private` (depende de T021, T022, T016)
- [X] T024 [US2] Rodar os testes T018 e T019 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 2 funcionam, cada uma de forma independente


---

## Phase 5: User Story 3 - Baixar o XML original (Priority: P2)

**Meta**: um cliente com `documents:xml` baixa o XML idêntico ao enviado

**Teste independente**: baixar os exemplos e um arquivo de 1 MiB e comparar byte a byte


### Testes da User Story 3 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "003/FR-###")]` para cada requisito que cobre.

- [X] T025 [P] [US3] Teste de unidade em `tests/FiscalDocuments.UnitTests/Documents/GetDocumentXmlHandlerTests.cs` com portas falsas: decifra com o identificador do documento, excluído (410), inexistente (404), e chave faltando ou etiqueta que não confere registra só o identificador do documento e o da chave e repete a exceção; cobre FR-009, FR-010
- [X] T026 [P] [US3] Teste de integração do download em `tests/FiscalDocuments.IntegrationTests/Documents/DocumentXmlTests.cs`: bytes idênticos nos três exemplos e num arquivo de 1 MiB, `application/xml`, arquivo `<id>.xml`, `Cache-Control: no-store`, 403 com `documents:read` sem `documents:xml`, 404, 410, e 500 sem detalhe quando uma segunda fábrica sobe sem a chave que cifrou o documento, com o log trazendo o identificador do documento e o da chave e nada do conteúdo; cobre FR-009, FR-010, FR-026, SC-003
- [X] T027 [US3] Rodar os testes T025 e T026 e confirmar que falham, guardando a saída da falha em `specs/003-gerenciamento/evidencias/us3-vermelho.txt` (princípio II)

### Implementação da User Story 3

- [X] T028 [P] [US3] Criar o caso de uso `GetDocumentXml` em `src/FiscalDocuments.Application/Documents/GetDocumentXml/`, que lê o conteúdo cifrado, decifra com o protetor da 002 e registra a falha sem o conteúdo (depende de T007)
- [X] T029 [US3] Criar `DocumentQueries.FindContentAsync` em `src/FiscalDocuments.Infrastructure/Persistence/` e o `GET /api/documents/{id}/xml` em `DocumentEndpoints.cs`, com o escopo do XML, `application/xml`, o arquivo `<id>.xml` e `Cache-Control: no-store` (depende de T028, T022)
- [X] T030 [US3] Rodar os testes T025 e T026 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 3 funcionam, cada uma de forma independente


---

## Phase 6: User Story 4 - Alterar o status com concorrência segura (Priority: P2)

**Meta**: um cliente com `documents:write` marca o documento como revisado com a versão certa, e dois pedidos da mesma versão não se sobrescrevem

**Teste independente**: alterar com a versão certa, antiga, ausente, com transição inválida e dois pedidos simultâneos


### Testes da User Story 4 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "003/FR-###")]` para cada requisito que cobre.

- [X] T031 [P] [US4] Teste de unidade em `tests/FiscalDocuments.UnitTests/Documents/ReviewDocumentHandlerTests.cs` com portas falsas: a ordem 404, 410, 412, 422, a transição única, repetir o status recusado, e versão mal formada tratada como antiga; cobre FR-011, FR-013
- [X] T032 [P] [US4] Teste de integração da alteração em `tests/FiscalDocuments.IntegrationTests/Documents/DocumentReviewTests.cs`: 200 com o documento, `ETag` novo e `updatedAt`, 428 sem `If-Match`, 412 com versão antiga, com `*`, com valor fraco e com valor ilegível, 422 ao repetir, 400 para corpo ilegível, com campo a mais e com status desconhecido, 410 para excluído mesmo com versão antiga, 404, e os dados fiscais iguais antes e depois, conforme `data-model.md` `Documento.updated_at`; cobre FR-011, FR-012, FR-013, FR-019
- [X] T033 [P] [US4] Teste de integração de concorrência em `tests/FiscalDocuments.IntegrationTests/Documents/ConcurrentReviewTests.cs`: dois pedidos simultâneos da mesma versão, repetidos 20 vezes, dão um 200 e um 412 e uma só alteração, e um reenvio do mesmo arquivo ao mesmo tempo não altera o documento; cobre FR-014, SC-004
- [X] T034 [US4] Rodar os testes T031 a T033 e confirmar que falham, guardando a saída da falha em `specs/003-gerenciamento/evidencias/us4-vermelho.txt` (princípio II)

### Implementação da User Story 4

- [X] T035 [P] [US4] Criar o caso de uso `ReviewDocument` em `src/FiscalDocuments.Application/Documents/ReviewDocument/`, com a ordem das verificações de `research.md` R6 (depende de T006, T007)
- [X] T036 [US4] Criar `DocumentCommands.ReviewAsync` em `src/FiscalDocuments.Infrastructure/Persistence/`, que grava o status e `updated_at` carregando a versão lida no `WHERE` e traduz o conflito do EF em "versão desatualizada", conforme `data-model.md` `Documento.xmin` (depende de T008)
- [X] T037 [US4] Criar o `PATCH /api/documents/{id}` em `DocumentEndpoints.cs`, com o escopo de escrita, a leitura do corpo só com `status`, o `If-Match` obrigatório e o `ETag` novo na resposta (depende de T035, T036, T023)
- [X] T038 [US4] Rodar os testes T031 a T033 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 4 funcionam, cada uma de forma independente


---

## Phase 7: User Story 5 - Excluir sem apagar o registro (Priority: P2)

**Meta**: um cliente com `documents:delete` exclui, a linha e o XML continuam, e reenviar o arquivo responde 409

**Teste independente**: excluir, repetir, listar, abrir, baixar, reenviar e excluir concorrendo com uma alteração


### Testes da User Story 5 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "003/FR-###")]` para cada requisito que cobre.

- [X] T039 [P] [US5] Teste de unidade em `tests/FiscalDocuments.UnitTests/Documents/DeleteDocumentHandlerTests.cs` com portas falsas: inexistente (404), já excluído (204), com e sem versão; cobre FR-015, FR-016
- [X] T040 [P] [US5] Teste de unidade em `tests/FiscalDocuments.UnitTests/Documents/ReceiveDeletedDocumentTests.cs` para o `ReceiveDocumentHandler` da 002: a chave de um documento excluído responde 409 `documento.excluido` com o mesmo conteúdo e com outro, sem gravar; cobre FR-018
- [X] T041 [P] [US5] Teste de integração da exclusão em `tests/FiscalDocuments.IntegrationTests/Documents/DocumentDeleteTests.cs`: 204, repetida 204, 404, `deleted_at` gravado, linha e conteúdo cifrado ainda no banco, status e `updated_at` iguais, 412 com versão antiga, depois da exclusão a lista não traz e detalhe, XML e alteração respondem 410, e o reenvio do mesmo arquivo e de outro com a mesma chave respondem 409 e o documento segue excluído, conforme `data-model.md` `Documento.deleted_at`; cobre FR-015, FR-016, FR-018, FR-019, SC-006
- [X] T042 [P] [US5] Teste de integração de concorrência em `tests/FiscalDocuments.IntegrationTests/Documents/ConcurrentDeleteTests.cs`: alteração e exclusão simultâneas, repetidas 20 vezes, deixam o documento excluído e consistente, e a alteração ou foi aplicada antes ou recebeu 412 ou 410; a exclusão sem `If-Match` não desfaz um status gravado por uma alteração concorrente; cobre FR-017, SC-005
- [X] T043 [US5] Rodar os testes T039 a T042 e confirmar que falham, guardando a saída da falha em `specs/003-gerenciamento/evidencias/us5-vermelho.txt` (princípio II)

### Implementação da User Story 5

- [X] T044 [P] [US5] Criar o caso de uso `DeleteDocument` em `src/FiscalDocuments.Application/Documents/DeleteDocument/` (depende de T007)
- [X] T045 [US5] Criar `DocumentCommands.DeleteAsync` em `src/FiscalDocuments.Infrastructure/Persistence/`, um `UPDATE` só de `deleted_at` com a versão opcional no `WHERE`, e uma leitura que separa 404, 204 e 412 quando nenhuma linha é atingida, conforme `data-model.md` `Documento.deleted_at` (depende de T008)
- [X] T046 [US5] Criar o `DELETE /api/documents/{id}` em `DocumentEndpoints.cs`, com o escopo de exclusão e o `If-Match` opcional (depende de T044, T045, T037)
- [X] T047 [US5] Fazer `DocumentStore.FindAsync` devolver `IsDeleted` e o `ReceiveDocumentHandler` responder 409 `documento.excluido` antes de comparar o conteúdo, em `src/FiscalDocuments.Infrastructure/Persistence/DocumentStore.cs` e `src/FiscalDocuments.Application/Documents/ReceiveDocument/ReceiveDocumentHandler.cs` (depende de T007)
- [X] T048 [US5] Rodar os testes T039 a T042 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 5 funcionam, cada uma de forma independente


---

## Phase 8: User Story 6 - Escopos, privacidade e documentação (Priority: P2)

**Meta**: cada operação exige o escopo certo, nada de dado pessoal vaza em resposta, erro ou log, e a API está documentada

**Teste independente**: chamar cada operação sem token e com escopo errado, varrer respostas e logs de um fluxo completo e conferir o documento OpenAPI


### Testes da User Story 6 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "003/FR-###")]` para cada requisito que cobre.

- [X] T049 [P] [US6] Teste de integração dos escopos em `tests/FiscalDocuments.IntegrationTests/Documents/ManagementScopesTests.cs`: cada uma das cinco operações responde 401 sem token e 403 com token que só tem outro escopo, sem gravar nem decifrar nada, e responde normalmente com o escopo dela; cobre FR-001, FR-009, FR-015, FR-022, SC-007
- [X] T050 [P] [US6] Teste de integração da privacidade em `tests/FiscalDocuments.IntegrationTests/Documents/ManagementLogPrivacyTests.cs`: capturando todos os logs de um fluxo completo (filtro por CPF e por CNPJ, detalhe, download, alteração, exclusão, erros 400, 404, 410, 412, 422 e 500), nenhum CPF inteiro, CNPJ, chave de acesso, nome, chave de cifra ou valor de filtro aparece em log nem em corpo de erro, e o download, a alteração e a exclusão deixam o identificador do documento, o caso de uso e o `sub`; cobre FR-006, FR-020, FR-021, FR-027, SC-002
- [X] T051 [P] [US6] Teste de integração das consultas em `tests/FiscalDocuments.IntegrationTests/Documents/QueryRateLimitTests.cs`: com o limite de envios em 3, dez consultas seguidas à lista e ao detalhe respondem 200; cobre FR-024
- [X] T052 [P] [US6] Teste de integração da documentação em `tests/FiscalDocuments.IntegrationTests/Documents/ManagementOpenApiTests.cs`: o documento OpenAPI traz as cinco operações com os filtros, os cabeçalhos `ETag` e `If-Match` e os códigos de resposta do contrato; cobre FR-025
- [X] T053 [US6] Rodar os testes T049 a T052 e registrar em `specs/003-gerenciamento/evidencias/us6-vermelho.txt` quais falham e quais já passam, porque os escopos e o log nasceram nas histórias anteriores (princípio II)

### Implementação da User Story 6

- [X] T054 [US6] Registrar o acesso do download do XML (a porta `IDocumentAuditLog`, implementada em `src/FiscalDocuments.Infrastructure/Logging/DocumentAuditLog.cs`, já existe e já cobre alteração e exclusão): fazer o `GetDocumentXmlHandler` chamar `XmlDownloaded` com o `sub` que o endpoint já passa, sem acrescentar log que a spec não pede. A Application não usa `ILogger`: o pacote de abstrações de log não chega a ela por via transitiva, e o plano diz sem pacote novo (depende de T028, T035, T044)
- [X] T055 [US6] Descrever as cinco operações no OpenAPI (resumo, parâmetros, cabeçalhos e respostas) em `src/FiscalDocuments.Api/Documents/DocumentEndpoints.cs` (depende de T037, T046, T029)
- [X] T056 [US6] Corrigir o que os testes T049 a T052 ainda apontarem, sem alterar nenhum deles; se nenhum falhar além do que T054 e T055 fecham, a tarefa fecha sem alteração
- [X] T057 [US6] Rodar os testes T049 a T052 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories até a 6 funcionam, cada uma de forma independente


---

## Phase 9: Polish & Cross-Cutting Concerns (acabamento e itens transversais)

**Objetivo**: documentos e registros que acompanham a feature

- [X] T058 [P] Ratificar o ADR 14 (status "Aceito", com a ordem das verificações do `PATCH` e o formato do `If-Match` da seção Descobertas do plano) em `docs/adr/0014-manter-o-documento-imutavel-e-excluir-sem-apagar.md`
- [X] T059 [P] Atualizar o `ROADMAP.md` e a tabela de situação do `README.md`, e acrescentar ao `README.md` exemplos de requisição e resposta da lista, do detalhe, do download, da alteração e da exclusão (FR-025)
- [X] T060 [P] Acrescentar a linha da 003 em `docs/estudo-de-caso/metricas.md` e as intervenções e prompts da feature em `docs/estudo-de-caso/`
- [X] T061 [P] Criar `specs/003-gerenciamento/verificacoes.txt` com a linha do FR-025 (o README traz os exemplos das cinco operações) e a do SC-008 (a tabela de limites de `docs/arquitetura.md` tem a lista e o `ROADMAP.md` põe a medição na 005), já que o desempenho é medido na 005
- [X] T062 Executar a validação de `quickstart.md` passo a passo contra a API e o PostgreSQL reais e guardar as saídas e os tempos em `specs/003-gerenciamento/evidencias/quickstart.txt`

---

## Phase 10: Validation (validação final, fixa)

**Objetivo**: provar com a saída real dos comandos que a feature está pronta para o PR. Se o /speckit-converge acrescentar uma fase de Convergence, rode estas tarefas de novo depois dela.

- [X] T063 Rodar `dotnet build` e confirmar zero avisos e zero erros
- [X] T064 Rodar `dotnet test` e confirmar que todos os testes passam
- [X] T065 Rodar `dotnet run tools/rastreabilidade.cs -- --executar-verificacoes` e confirmar que todo FR das specs tem evidência (constitution, princípio II)
- [X] T066 Rodar `dotnet format --verify-no-changes` e confirmar que não há mudança
- [X] T067 Rodar `dotnet list package --vulnerable --include-transitive` e confirmar que não há pacote vulnerável
- [ ] T068 Abrir o PR da feature em rascunho, colar na descrição as saídas reais de T063 a T067 e a lista de testes existentes alterados, marcar o PR como pronto para revisão e avisar a pessoa, que faz o merge (gate 3)

---

## Dependências e ordem de execução

### Dependências entre fases

- **Setup (Phase 1)**: sem dependências
- **Foundational (Phase 2)**: depende do Setup; BLOQUEIA todas as user stories
- **User Stories (Phase 3 a 8)**: dependem da fase Foundational
  - US1 vem primeiro: a consulta e o endpoint da lista, que o catálogo de teste exercita
  - US2 depende da consulta da US1 (T015) e do endpoint (T016)
  - US3 depende da consulta de detalhe da US2 (T022)
  - US4 depende do endpoint de detalhe da US2 (T023), porque o `ETag` nasce lá
  - US5 depende da alteração da US4 (T037) para os testes de concorrência, e altera o caso de uso de envio da 002
  - US6 depende de todas as outras, porque varre o fluxo completo
- **Polish (Phase 9)**: depende de todas as user stories
- **Validation (Phase 10)**: depende de todas as anteriores, inclusive Convergence

### Dependências entre user stories

- **US1 (P1)** e **US2 (P1)**: começam depois da Foundational; a US2 depois da US1
- **US3 (P2)**, **US4 (P2)**, **US5 (P2)**: dependem da US2; todas tocam em `DocumentEndpoints.cs`, então vêm em sequência
- **US6 (P2)**: depois das outras cinco

### Dentro de cada user story

- Os testes são escritos primeiro e DEVEM falhar antes da implementação
- Casos de uso e portas antes da persistência, e essa antes do endpoint
- A história termina com os testes dela passando, sem nenhum teste alterado para passar

### Oportunidades de paralelismo

- Foundational: os testes T002 a T004 em paralelo; T006 e T007 em paralelo
- Cada história: os testes de unidade e de integração em paralelo, e o caso de uso em paralelo com a persistência quando não tocam o mesmo arquivo
- Polish: T058 a T061 em paralelo

---

## Estratégia de implementação

### MVP primeiro (só as User Stories 1 e 2)

1. Concluir a Phase 1: Setup
2. Concluir a Phase 2: Foundational
3. Concluir as Phases 3 e 4: lista e detalhe
4. PARAR e VALIDAR: listar o catálogo, filtrar por CPF e abrir um detalhe com `ETag`

### Entrega incremental

1. Setup + Foundational → base pronta
2. US1 e US2 → consulta (MVP)
3. US3 → o XML
4. US4 → a alteração concorrente
5. US5 → a exclusão e o 409 no reenvio
6. US6 → escopos, privacidade e documentação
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

- [X] T069 Corrigir `specs/003-gerenciamento/contracts/http.md` para dizer que um `id` que não é um identificador válido responde 404 do roteador, em ProblemDetails e sem `code`, e que só o documento que não existe leva `documento.nao_encontrado`, porque o contrato promete o `code` nos dois casos e o código só o entrega em um per FR-008 (partial)
