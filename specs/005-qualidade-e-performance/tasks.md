---

description: "Lista de tarefas da feature 005-qualidade-e-performance"
---

# Tarefas: Qualidade e performance

**Entrada**: documentos de design em `/specs/005-qualidade-e-performance/`

**Pré-requisitos**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Testes**: obrigatórios. Toda user story tem tarefas de teste, e elas vêm antes do código: escrever o teste, rodar e ver falhar, só então implementar. Cada tarefa de teste cita os FR e SC que cobre. Cada teste NUnit declara o requisito com `[Property("Requisito", "005/FR-###")]`, um atributo por requisito. O que a carga mede leva o comentário `Requisito: 005/FR-###` no script k6, com o limite que o faz falhar. O que não cabe num teste vai em `verificacoes.txt` (T053). Para o script e o comando da carga, o "vermelho" é a execução que falha porque o que ela exige ainda não existe, ou o controle negativo que prova que o limite faz o comando falhar.

**Teste existente**: não altere um teste que já existe para fazer a implementação passar. Se o teste está errado, a spec muda primeiro, e o PR registra a mudança. Esta feature não prevê alterar nenhum teste anterior; a única exceção possível é T016: se uma migration de desempenho for necessária, os testes de migration da 001 e da 002 passam a esperar a nova migration, a spec muda primeiro e o PR lista os dois. Um teste anterior que falhe depois da mudança de contrato (T029 a T032) indica que a spec anterior pedia outro comportamento, e a spec muda primeiro.

**Organização**: as tarefas são agrupadas por user story, para que cada história seja implementada e testada de forma independente. A confirmação das duas hipóteses da pesquisa (R5 e R6) está na fase Foundational, porque a carga depende delas.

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
- **[Story]**: a user story a que a tarefa pertence (US1 a US5)
- Tarefas de teste citam os requisitos cobertos (ex.: "cobre FR-001, SC-002")

## Convenções de caminho

Os projetos estão em `docs/arquitetura.md`, seção "Camadas", e os arquivos de cada um em `plan.md`, seção "Project Structure". Os testes de integração do contrato ficam em `tests/FiscalDocuments.IntegrationTests/Documents/` e `.../Summaries/`, os da massa em `.../Load/`, e os scripts da carga em `tests/load/`. A evidência fica em `specs/005-qualidade-e-performance/evidencias/`.

## Phase 1: Setup (infraestrutura compartilhada)

**Objetivo**: o projeto de apoio da massa e a estrutura da carga

- [X] T001 Criar o projeto `tests/FiscalDocuments.LoadSeed/FiscalDocuments.LoadSeed.csproj` (executável, referências só a Application e Infrastructure, `Compile Include="..\Shared\XmlSamples.cs"` como nos outros projetos de teste) com um `Program.cs` mínimo, e acrescentá-lo a `FiscalDocuments.slnx` (sem pacote novo)
- [X] T002 [P] Criar a estrutura `tests/load/` com `lib/`, e acrescentar ao `docs/arquitetura.md` (Camadas e Testes) o `tests/FiscalDocuments.LoadSeed` e a nota de que o plano da 005 define a massa e o alcance das duas APIs, em vez de "A 005 define"

---

## Phase 2: Foundational (pré-requisitos que bloqueiam)

**Objetivo**: confirmar as duas hipóteses de que a carga depende, antes de escrever os cenários

**CRÍTICO**: nenhuma user story da carga (US1 e US2) começa antes do fim desta fase

- [X] T003 Confirmar a hipótese R6: subir uma API em Release com `ASPNETCORE_ENVIRONMENT=Development` e a chave de assinatura só pelas variáveis `Authentication__Schemes__Bearer__SigningKeys__0__Issuer`, `__Value` e `__Length`, montar um JWT HS256 com `k6/crypto` em `tests/load/lib/jwt.js` e conseguir 200 em `GET /api/documents`; registrar em `specs/005-qualidade-e-performance/evidencias/hipoteses.txt` o resultado (se falhar, adotar o plano B de `research.md` R6 e registrar a mudança no plano, sem segredo em arquivo versionado)
- [X] T004 Confirmar a hipótese R5: com a API em Release no ambiente `Development`, olhar o log de uma rajada de 200 pedidos e confirmar que nenhum log por pedido fica ligado no nível `Information` para comandos do EF; se ficar, definir o nível por variável de ambiente no comando da carga; registrar em `evidencias/hipoteses.txt`

---

## Phase 3: User Story 1 - Medir o desempenho da ingestão e das consultas (Priority: P1)

**Objetivo**: um comando recria o ambiente de carga, carrega a massa, sobe 2 APIs e 2 Workers e roda os cinco cenários com um limite por cenário

**Teste independente**: rodar `tests/load/rodar.sh`, ler `evidencias/carga.txt` e baixar um limite de propósito para ver o comando falhar

### Testes da história (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.

- [X] T005 [P] [US1] Teste de unidade da massa em `tests/FiscalDocuments.UnitTests/Load/MassGeneratorTests.cs` (o `MassGenerator` entra no projeto de unidade por `Compile Include` do arquivo, sem referência ao executável): a mesma semente gera a mesma sequência; a proporção de 70/20/10 e as 12 UFs; emitentes metade CNPJ e metade CPF com dígito verificador válido; datas de 2026-04-01 a 2026-04-30; valores de 10,00 a 9.999,99; número único por tipo; nenhum documento no dia 2027-01-15; os XMLs passam pelo leitor de XML da Application (cobre FR-004, FR-006)
- [X] T006 [P] [US1] Teste de integração do semeador em `tests/FiscalDocuments.IntegrationTests/Load/LoadSeedTests.cs`, com banco próprio: semear 300 documentos pelo mesmo caminho do `LoadSeed`; todos os 300 existem, todos os eventos do outbox ficam com `sent_at`, nenhum pendente, `daily_summaries` e `summarized_documents` vazias, o download de um sorteado devolve o XML original com a chave de cifra do ambiente, e a segunda execução com a mesma semente em banco novo gera os mesmos 300 identificadores de chave de acesso (cobre FR-004, FR-007)
- [X] T007 [P] [US1] Regras de arquitetura em `tests/FiscalDocuments.ArchitectureTests/LoadSeedRulesTests.cs`: o `LoadSeed` declara só Application e Infrastructure (mais o código compartilhado de teste), nenhum projeto de `src/` o referencia e ele não usa o RabbitMQ; o projeto entra nas referências de `FiscalDocuments.ArchitectureTests.csproj` e `ArchitectureRules` ganha a constante do `LoadSeed` (cobre FR-004)
- [X] T008 [US1] Rodar T005 a T007 e confirmar que falham (o `MassGenerator` e o `Program` ainda não existem), guardando a saída em `evidencias/us1-vermelho.txt`

### Implementação da história

- [X] T009 [US1] Criar `tests/FiscalDocuments.LoadSeed/MassGenerator.cs` (semente fixa, distribuição de R3, XMLs pelos construtores `NfeSample`, `CteSample` e `NfseSample`) até T005 passar (depende de T008)
- [X] T010 [US1] Implementar `tests/FiscalDocuments.LoadSeed/Program.cs` per `contracts/carga.md`: monta o contêiner de serviços da API (`AddApplication(IsApiUseCase)`, `AddPersistence`, `AddDocumentProtection`), aplica as migrations, envia pelo `ReceiveDocumentCommand` com 8 em paralelo, marca o outbox como enviado com um `UPDATE` e imprime documentos e duração; opções `--quantidade` e a semente fixa; chaves só por variável de ambiente; até T006 e T007 passarem (depende de T009)
- [X] T011 [P] [US1] Criar `tests/load/lib/jwt.js` (JWT HS256 com `k6/crypto`, `sub` por usuário virtual, escopos de leitura, escrita e XML, validade de 1 hora), `tests/load/lib/xml.js` (NF-e novo com chave, número e emissão em 2027-01-15 únicos por usuário e iteração, valor em centavos inteiros) e `tests/load/lib/alvos.js` (a API do usuário `__VU` é `__VU % 2`, portas 5081 e 5082), a partir do resultado de T003 (cobre FR-005, FR-006)
- [X] T012 [US1] Criar `tests/load/cenarios.js` com os cinco cenários em sequência (envio, listagem, detalhe, resumo e download; 20 usuários, 30 s, `startTime` a cada 40 s), os `thresholds` por cenário (p95 de 100, 200, 50, 50 e 50 ms e erro abaixo de 1%, com erro contado pelo status esperado), o envio com `sleep(1)`, os filtros e sorteios de R7, o `setup()` que lê os identificadores e dias da massa, e o `handleSummary` que escreve `resultado-carga.json` (`data-model.md`, Resultado da carga); os comentários `Requisito: 005/FR-001`, `005/FR-002`, `005/FR-005`, `005/FR-006` e `005/FR-007` no topo, com os limites ao lado (depende de T011)
- [X] T013 [US1] Criar `tests/load/rodar.sh` per `contracts/carga.md`, etapas 1 a 5 e 7: pré-condições (código 2), chaves e chave de assinatura gerados na execução, descrição da máquina, recriação do banco `fiscal_documents_carga` e do vhost `carga`, compilação em Release, `LoadSeed`, 2 APIs e 2 Workers com espera por `/health/ready`, k6 por binário ou por `grafana/k6:1.4.2`, evidência `carga.txt` sem as seções de integridade, varredura contra token, nome de usuário e nome da máquina (código 4), e limpeza com `trap` em qualquer saída; o k6 do contêiner alcança as APIs por `host.docker.internal` fora do Linux e por `--network host` no Linux (depende de T010, T012; cobre FR-003, FR-008, FR-009, FR-010, SC-007)
- [X] T014 [US1] Rodar `tests/load/rodar.sh` com a massa completa; guardar a saída real em `evidencias/carga.txt`, a duração da massa e o resultado de cada cenário (cobre SC-001, SC-003)
- [X] T015 [US1] Controle negativo: rodar o k6 do cenário de detalhe com o limite baixado para 1 ms, sem editar o arquivo versionado (variável de ambiente do limite no `cenarios.js`), e guardar em `evidencias/us1-limite.txt` que o comando sai com código 1 e diz cenário e limite (cobre FR-002, SC-001)
- [X] T016 [US1] Se T014 mostrar um p95 acima do limite da arquitetura: escrever primeiro um teste que reproduza o gargalo (plano da consulta ou índice), corrigir a consulta ou criar a migration `AjustesDeDesempenho` (neste caso, acrescentar o FR à spec e atualizar `tests/FiscalDocuments.IntegrationTests/Persistence/MigrationTests.cs` e `.../Documents/IngestionMigrationTests.cs` para esperar a nova migration, como na 004, e listar os dois no PR), e repetir T014; se nenhum limite for ultrapassado, registrar em `evidencias/us1-ajustes.txt` que nenhum ajuste foi necessário (cobre SC-001)
- [X] T017 [US1] Rodar T005 a T007 e a suíte inteira e guardar o verde em `evidencias/us1-verde.txt`, mais três rodadas seguidas da integração (cobre FR-001 a FR-010)

---

## Phase 4: User Story 2 - Provar que nenhum documento se perde nem soma duas vezes sob carga (Priority: P1)

**Objetivo**: depois da carga com 2 APIs e 2 Workers, o resumo do dia dos envios bate com os envios aceitos, sem evento pendente e sem mensagem nas filas de erro e de rejeitadas

**Teste independente**: rodar `tests/load/rodar.sh` e ler a seção Integridade da evidência; forçar uma diferença e ver o comando sair com código 3

### Testes da história (obrigatórios, antes do código)

- [X] T018 [US2] Rodar `tests/load/rodar.sh` (que ainda não tem a etapa de integridade) e confirmar que a evidência não traz a seção Integridade nem o resultado final `APROVADO`, e que `integridade.js` não existe; guardar em `evidencias/us2-vermelho.txt` (cobre FR-011, FR-012, FR-013)

### Implementação da história

- [X] T019 [US2] Criar `tests/load/integridade.js`: lê de `resultado-carga.json` a quantidade de 201 e a soma em centavos do envio, consulta `GET /api/summaries?date=2027-01-15` na API 1 até a contagem e o total baterem ou até 120 s, e falha com a diferença (esperado e encontrado) via `exec.test.abort`; comentários `Requisito: 005/FR-011` e `005/FR-013`, com os 120 s e a igualdade exata ao lado (depende de T018)
- [X] T020 [US2] Acrescentar ao `tests/load/rodar.sh` a etapa 6 de `contracts/carga.md`: roda `integridade.js`, depois `outbox_messages` sem `sent_at` pelo `psql` do contêiner do PostgreSQL e as filas `carga.summary.error` e `carga.summary.rejected` pela API de gerenciamento do RabbitMQ; cada conferência com sua mensagem, código de saída 3 se alguma falhar, e a seção Integridade e o resultado final na evidência (cobre FR-011, FR-012, FR-013)
- [X] T021 [US2] Rodar `tests/load/rodar.sh` por inteiro, com 2 APIs e 2 Workers, e guardar a saída real em `evidencias/carga.txt` (substitui a de T014), com as contagens do resumo e do envio (cobre SC-002)
- [X] T022 [US2] Controles negativos, guardados em `evidencias/us2-negativos.txt`: (1) `integridade.js` com a contagem esperada somada de 1, sem editar o arquivo versionado (variável de ambiente), sai com código 3 e mostra os dois valores; (2) uma mensagem posta à mão em `carga.summary.rejected` faz a etapa de filas sair com código 3 (cobre FR-012, FR-013)
- [X] T023 [US2] Rodar a suíte inteira e guardar o verde em `evidencias/us2-verde.txt` (cobre FR-011 a FR-013)

---

## Phase 5: User Story 3 - Corrigir o contrato apontado pela revisão externa (Priority: P1)

**Objetivo**: 415 para todo envio que não é `multipart/form-data`, o envio descrito no OpenAPI e 400 para parâmetro de consulta desconhecido na lista e no resumo

**Teste independente**: enviar um formulário URL-encoded e ver o 415, ler o OpenAPI do envio e pedir a lista e o resumo com um parâmetro desconhecido e ver o 400

### Testes da história (obrigatórios, antes do código)

- [X] T024 [P] [US3] Teste de integração em `tests/FiscalDocuments.IntegrationTests/Documents/UploadMediaTypeTests.cs`: `application/x-www-form-urlencoded` com um campo `file`, `multipart/mixed`, `application/json`, `text/plain` e sem tipo respondem 415 com `envio.nao_multipart` e nada é gravado (nenhuma linha em `documents` nem `outbox_messages`); `multipart/form-data` com `boundary` e `charset`, em maiúsculas e minúsculas, segue o fluxo normal e dá 201; 401, 403 e 429 vêm antes do 415; o corpo não é lido (cobre FR-014, SC-004)
- [X] T025 [P] [US3] Teste de integração em `tests/FiscalDocuments.IntegrationTests/Documents/UploadOpenApiTests.cs`: o documento `/openapi/v1.json` traz no `POST /api/documents` o `requestBody` `multipart/form-data` com `file` obrigatório e binário, as respostas 201 (com `Location`), 200, 400, 401, 403, 409, 413, 415, 422 e 429 (com `Retry-After`), e o esquema do corpo de sucesso (cobre FR-015, SC-004)
- [X] T026 [P] [US3] Teste de integração em `tests/FiscalDocuments.IntegrationTests/Documents/UnknownQueryParameterTests.cs`: na lista, `uf=PE`, `?foo=`, um nome que parece um CPF e `issuerUF=PE` (este com caixa diferente, aceito e com 200); o 400 tem o código `consulta.parametro_desconhecido` e o corpo não contém o nome nem o valor do parâmetro; sem token dá 401 e sem escopo 403 antes do 400; um parâmetro conhecido com valor inválido continua com o `consulta.parametro_invalido` da 003 (cobre FR-016, SC-004)
- [X] T027 [P] [US3] Teste de integração em `tests/FiscalDocuments.IntegrationTests/Summaries/UnknownQueryParameterTests.cs`: no resumo, `day=2026-05-10` com `date` presente e sem ela, `Date=2026-05-10` (aceito) e o corpo do 400 sem nome nem valor (cobre FR-016, SC-004)
- [X] T028 [US3] Rodar T024 a T027 e confirmar que falham, guardando a saída em `evidencias/us3-vermelho.txt`; anotar quais já passam e por quê (o `envio.nao_multipart` por `multipart/mixed` e sem tipo já passava)

### Implementação da história

- [X] T029 [US3] Em `src/FiscalDocuments.Api/Documents/DocumentEndpoints.cs`, trocar `HasFormContentType` pela conferência exata do tipo de mídia `multipart/form-data` (`MediaTypeHeaderValue`, sem diferença de caixa, ignorando parâmetros) e declarar no mapeamento do envio as respostas 201, 200, 400, 401, 403, 409, 413, 415, 422 e 429 e a marca do transformador (per `research.md` R12 e R13; cobre FR-014, FR-015) (depende de T028)
- [X] T030 [P] [US3] Criar `src/FiscalDocuments.Api/OpenApi/UploadOperationTransformer.cs` e registrá-lo em `OpenApiExtensions.cs`: `requestBody` `multipart/form-data` com `file` obrigatório e binário, o cabeçalho `Location` do 201 e o `Retry-After` do 429 (depende de T028; cobre FR-015)
- [X] T031 [P] [US3] Criar `src/FiscalDocuments.Api/Endpoints/QueryParameterFilter.cs`, um `IEndpointFilter` com os nomes do contrato, sem diferença de caixa, que responde 400 `consulta.parametro_desconhecido` com a mensagem fixa "A consulta traz um parâmetro que o contrato não tem.", sem nome nem valor (depende de T028)
- [X] T032 [US3] Aplicar o filtro à lista em `DocumentEndpoints.cs` e ao resumo em `SummaryEndpoints.cs`, depois da autorização e antes do handler (depende de T029, T031)
- [X] T033 [US3] Rodar T024 a T027 e a suíte de integração inteira, sem alterar nenhum teste anterior, e guardar o verde em `evidencias/us3-verde.txt` (cobre FR-014 a FR-016)
- [X] T034 [P] [US3] Criar `docs/adr/0022-recusar-parametros-de-consulta-desconhecidos.md` (status "Aceito na 005", contexto da revisão externa, decisão, consequências), no formato dos ADRs anteriores, e acrescentar a regra à seção Contrato público de `docs/arquitetura.md` (cobre FR-016)
- [X] T035 [US3] Registrar a mudança nos contratos: a linha do 415 em `specs/002-ingestao/contracts/http.md`, o erro `consulta.parametro_desconhecido` em `specs/003-gerenciamento/contracts/http.md` e em `specs/004-processamento-assincrono/contracts/http.md`, cada uma com a referência "alterado pela 005" (cobre FR-017)

---

## Phase 6: User Story 4 - Operar com segurança a partir do README (Priority: P2)

**Objetivo**: a chave de busca pertence ao banco (com prova), o Compose só escuta em `127.0.0.1` e o README diz o que a operação precisa saber

**Teste independente**: reiniciar a API com a mesma chave no mesmo banco e reenviar; ler o Compose e o README

### Testes da história (obrigatórios, antes do código)

- [X] T036 [P] [US4] Teste de integração em `tests/FiscalDocuments.IntegrationTests/Documents/SearchKeyRestartTests.cs`: com dois `ApiFactory` seguidos sobre o mesmo banco e as mesmas chaves, uma NF-e com emitente CNPJ e outra com emitente CPF reenviadas depois do reinício respondem 200 com o mesmo `id`, e a lista por `issuer` e por `recipient` encontra cada uma; controle negativo: reiniciar com outra `IndexKey` faz o reenvio responder 201 com outro `id`, e a busca por `issuer` não encontra o documento antigo (cobre FR-018, SC-004)
- [X] T037 [US4] Rodar T036 e confirmar o que falha ou passa, guardando em `evidencias/us4-vermelho.txt`; o teste de reinício deve passar hoje (a regra já vale no código) e o controle negativo documenta o motivo do aviso; as verificações do Compose e do README (T053) falham antes das tarefas T038 a T040 (cobre FR-019, FR-020, FR-021)

### Implementação da história

- [X] T038 [US4] Em `docker-compose.yml`, publicar o PostgreSQL, o RabbitMQ e o painel do RabbitMQ só em `127.0.0.1` (`"127.0.0.1:${POSTGRES_PORT:-5432}:5432"` e equivalentes), mantendo as portas configuráveis (cobre FR-020)
- [X] T039 [US4] No `README.md`: o aviso da chave de busca no banco (FR-019) já está no passo 2; acrescentar que só o Worker usa o RabbitMQ no começo de "Como rodar", repetir a justificativa do PostgreSQL com a referência ao ADR 4, e dizer que o Compose só escuta em `127.0.0.1` (cobre FR-019, FR-021)
- [X] T040 [US4] No `README.md`: seção "Teste de carga" com o comando `tests/load/rodar.sh`, as pré-condições, onde fica o resultado e o tempo esperado, e retirar da seção Situação o aviso de cada defeito que as tarefas T029 a T032 e T038 corrigiram (cobre FR-021, SC-003)
- [X] T041 [US4] Rodar T036 e a suíte inteira e guardar o verde em `evidencias/us4-verde.txt` (cobre FR-018)

---

## Phase 7: User Story 5 - Ver cada requisito ligado à sua prova e auditar as dependências (Priority: P2)

**Objetivo**: a matriz requisito → prova gerada e conferida, e a auditoria das dependências, das imagens e das ferramentas

**Teste independente**: gerar a matriz, mudar uma marcação sem regenerar e ver a auditoria falhar; ler a auditoria

### Testes da história (obrigatórios, antes do código)

- [X] T042 [P] [US5] Teste em `tests/FiscalDocuments.UnitTests/Tools/TraceabilityMatrixTests.cs` (ao lado dos testes do script) que roda `dotnet run tools/rastreabilidade.cs -- --raiz <pasta temporária>` sobre uma árvore mínima criada pelo teste: `--matriz` escreve `docs/matriz-requisitos.md` com o teste (arquivo e método), o script de carga e a verificação que citam cada requisito, em ordem ordinal e sem data; a segunda geração é idêntica byte a byte; sem `--matriz`, uma matriz diferente da gerada faz a auditoria sair com erro e dizer o comando; sem matriz versionada a auditoria passa como hoje (cobre FR-022, FR-023, SC-005)
- [X] T043 [P] [US5] Teste em `tests/FiscalDocuments.ArchitectureTests/ExternalToolsListedTests.cs`: toda imagem de `docker-compose.yml` e a do k6 em `tests/load/rodar.sh` aparece em `docs/dependencias.md` numa linha de lista com marcadores, com versão fixa (sem `latest`) e licença, e o arquivo não traz essas linhas como tabela (cobre FR-024, SC-006)
- [X] T044 [US5] Rodar T042 e T043 e confirmar que falham, guardando a saída em `evidencias/us5-vermelho.txt`

### Implementação da história

- [X] T045 [US5] Em `tools/rastreabilidade.cs`, guardar para cada requisito as provas (teste com arquivo e método, carga com o script, verificação com o comando), a opção `--matriz` e a conferência no modo normal per `contracts/matriz.md`, sem mudar a saída de hoje quando não há matriz (depende de T044; cobre FR-022, FR-023)
- [X] T046 [US5] Gerar `docs/matriz-requisitos.md` com `dotnet run tools/rastreabilidade.cs -- --matriz` e conferir que todos os requisitos das features 001 a 005 têm prova (cobre FR-022, SC-005); regenerar a matriz a cada tarefa seguinte que acrescente ou mude uma marcação `Requisito`, e de novo em T058
- [X] T047 [P] [US5] Em `docs/dependencias.md`, acrescentar a seção "Imagens e ferramentas fora dos pacotes" em lista com marcadores (nunca tabela), com `postgres:17.12-alpine` (licença PostgreSQL), `rabbitmq:4.4.1-management-alpine` (MPL-2.0) e `grafana/k6:1.4.2` (AGPL-3.0, processo separado, não distribuído com o código), e o texto de que a lista do ADR 21 vale só para pacotes (cobre FR-024)
- [X] T048 [US5] Rodar a auditoria e guardar a saída real em `evidencias/auditoria.txt`: `dotnet list package --vulnerable --include-transitive` em todos os projetos, o `DependencyPolicyTests` e a conferência de `docs/dependencias.md` (cobre FR-024, FR-025, SC-006)
- [X] T049 [US5] Rodar T042, T043 e a suíte inteira e guardar o verde em `evidencias/us5-verde.txt` (cobre FR-022 a FR-025)

---

## Phase 8: Polish & Cross-Cutting Concerns (acabamento e itens transversais)

**Objetivo**: documentos e registros que acompanham a feature

- [X] T050 [P] Atualizar o `ROADMAP.md` (005 como feita ao fim) e a tabela de situação e a seção Situação do `README.md`, que não devem mais avisar nenhum defeito corrigido (cobre FR-021)
- [X] T051 [P] Acrescentar a linha da 005 em `docs/estudo-de-caso/metricas.md` e as intervenções e prompts da feature em `docs/estudo-de-caso/`
- [X] T052 [P] Atualizar `docs/arquitetura.md`, seção Limites de desempenho, para apontar para `specs/005-qualidade-e-performance/plan.md` e `contracts/carga.md` como a definição da massa e do alcance das duas APIs (cobre FR-003)
- [X] T053 [P] Criar `specs/005-qualidade-e-performance/verificacoes.txt` com as linhas dos requisitos que não cabem num teste: FR-003 (o `rodar.sh` compila em Release, sobe 2 APIs e 2 Workers e semeia 100000 por padrão), FR-008 (o `rodar.sh` só usa o banco `fiscal_documents_carga` e o vhost `carga`), FR-009 (o `rodar.sh` não grava chave nem token em arquivo versionado e a evidência não tem `eyJ`), FR-010 (a evidência `carga.txt` existe, com as seções, sem nome de usuário nem da máquina), FR-012 (o `rodar.sh` confere o outbox e as duas filas), FR-019 e FR-021 (o README traz o aviso da chave de busca, a justificativa do PostgreSQL e o comando da carga), FR-020 (as três portas do Compose em `127.0.0.1`), FR-024 e FR-025 (a seção de imagens e a auditoria existem)
- [X] T054 Executar a validação de `quickstart.md` passo a passo e guardar as saídas e os tempos em `evidencias/quickstart.txt`
- [X] T055 Seguir o README num clone novo desta branch (como na entrega: sem os segredos da máquina, contêineres novos), inclusive o passo da carga com a massa reduzida (`--quantidade 2000`), e guardar a saída em `evidencias/readme.txt`

---

## Phase 9: Validation (validação final, fixa)

**Objetivo**: provar com a saída real dos comandos que a feature está pronta para o PR. Se o /speckit-converge acrescentar uma fase de Convergence, rode estas tarefas de novo depois dela.

- [X] T056 Rodar `dotnet build` e confirmar zero avisos e zero erros
- [X] T057 Rodar `dotnet test` e confirmar que todos os testes passam, três vezes seguidas na integração
- [X] T058 Regenerar `docs/matriz-requisitos.md` com `--matriz` e rodar `dotnet run tools/rastreabilidade.cs -- --executar-verificacoes` e confirmar que todo FR das specs tem evidência e a matriz bate (constitution, princípio II)
- [X] T059 Rodar `dotnet format --verify-no-changes` e confirmar que não há mudança
- [X] T060 Rodar `dotnet list package --vulnerable --include-transitive` e confirmar que não há pacote vulnerável
- [X] T061 Guardar as saídas de T056 a T060 em `evidencias/validacao.txt`
- [ ] T062 Abrir o PR da feature em rascunho, colar na descrição as saídas reais de T056 a T060, a evidência da carga (`carga.txt`) e a lista de testes existentes alterados (nenhum esperado), marcar o PR como pronto para revisão e avisar a pessoa, que faz o merge (gate 3)

---

## Dependências e ordem de execução

### Dependências entre fases

- **Setup (Phase 1)**: sem dependências
- **Foundational (Phase 2)**: depende do Setup; BLOQUEIA a US1 e a US2
- **US1 (Phase 3)**: depende da Foundational (T003 para os tokens, T004 para o ambiente)
- **US2 (Phase 4)**: depende da US1 (o `rodar.sh` e o resultado do cenário de envio)
- **US3 (Phase 5)**: depende só do Setup; pode rodar antes ou em paralelo à US1
- **US4 (Phase 6)**: depende só do Setup; T040 depende de T013 (o comando existe) e de T029 a T032
- **US5 (Phase 7)**: depende de todas as marcações `Requisito` já escritas; T043 depende de T013 e T038
- **Polish (Phase 8)**: depende de todas as user stories
- **Validation (Phase 9)**: depende de todas as anteriores, inclusive Convergence

### Dentro de cada história

- Testes e vermelho primeiro, depois o código, depois o verde
- Os arquivos que a US3 altera (`DocumentEndpoints.cs`) não são tocados pela US1, então as duas podem andar em paralelo

### Oportunidades de paralelismo

- T005, T006 e T007; T024 a T027; T030 e T031; T042 e T043; T050 a T053 em arquivos diferentes

---

## Estratégia de implementação

1. **Contrato primeiro (US3)** é rápido e tira da frente os defeitos que a revisão externa achou; depois a **carga (US1 e US2)**, porque o resultado dela pode pedir um ajuste (T016) que muda a API.
2. A medição define o que a feature entrega: se um limite da arquitetura não for atingido, o ajuste é feito aqui, e mudar um limite exige ADR e aprovação da pessoa.
3. A matriz e a auditoria (US5) ficam por último entre as histórias porque dependem de todas as marcações `Requisito` estarem escritas.
4. Cada história termina com a suíte inteira verde, rodada mais de uma vez antes do commit; nunca encadear o commit depois dos testes.

## Notas

- `[P]` quer dizer arquivos diferentes e nenhuma dependência de tarefa incompleta
- O `[USn]` liga a tarefa à história, para a rastreabilidade
- Confirme que os testes falham antes de implementar
- Marque a tarefa como `[X]` ao concluí-la
- A evidência é sempre a saída real do comando

---

## Phase 10: Convergence

- [X] T063 Acrescentar em `tests/FiscalDocuments.IntegrationTests/Documents/UploadMediaTypeTests.cs` um teste de um corpo `application/x-www-form-urlencoded` de 2 MiB que responde 415 `envio.nao_multipart` (e não 413), provando que o tipo é conferido antes da leitura do corpo e do limite de tamanho, com `[Property("Requisito", "005/FR-014")]`, per FR-014 (partial)
- [X] T064 Atualizar em `specs/005-qualidade-e-performance/plan.md` a seção Project Structure para os arquivos de teste onde ficaram (`tests/FiscalDocuments.UnitTests/Load/MassGeneratorTests.cs`, `tests/FiscalDocuments.UnitTests/Tools/TraceabilityMatrixTests.cs`, `tests/FiscalDocuments.ArchitectureTests/ExternalToolsListedTests.cs`) e para o fato de os testes compilarem `MassGenerator.cs` e `MassSeeder.cs` por `Compile Include`, per plan: Project Structure (partial)
