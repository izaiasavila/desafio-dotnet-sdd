---

description: "Lista de tarefas da feature 001-fundacao"
---

# Tarefas: Fundação

**Entrada**: documentos de design em `/specs/001-fundacao/`

**Pré-requisitos**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Testes**: obrigatórios. Toda user story tem tarefas de teste, e elas vêm antes do código: escrever o teste, rodar e ver falhar, só então implementar. Cada tarefa de teste cita os FR e SC que cobre. Cada teste declara o requisito com o atributo NUnit `[Property("Requisito", "001/FR-012")]`, com o número da feature, um por requisito coberto. FR medido por carga leva o comentário `Requisito: NNN/FR-012` no script k6 (constitution, princípio II). Nesta feature não há FR medido por carga.

**Teste existente**: não altere um teste que já existe para fazer uma implementação passar. Se o teste está errado, a spec muda primeiro, e o PR registra a mudança.

**Organização**: as tarefas são agrupadas por user story, para que cada história seja implementada e testada de forma independente.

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
- Citações `data-model.md` `Entidade.campo` apontam para a definição canônica das restrições

## Convenções de caminho

Os projetos estão em `docs/arquitetura.md`, seção "Camadas", e os arquivos de cada um em `plan.md`, seção "Project Structure". Nesta feature não existem o Worker nem `tests/load`.

## Phase 1: Setup (infraestrutura compartilhada)

**Objetivo**: solução, build fixado e ambiente local, sem código de comportamento

- [X] T001 Criar `global.json` com o SDK fixado, `.config/dotnet-tools.json` com `dotnet-ef` na versão do EF Core de research.md R1, `.editorconfig` e `Directory.Build.props` com `net10.0`, `Nullable`, `TreatWarningsAsErrors` e `NuGetAudit` em modo `all`
- [X] T002 Criar `Directory.Packages.props` com `CentralPackageTransitivePinningEnabled` e todas as versões de research.md R1
- [X] T003 Criar `FiscalDocuments.slnx` e os sete projetos (`src/FiscalDocuments.Domain`, `.Application`, `.Infrastructure`, `.Api` e `tests/FiscalDocuments.UnitTests`, `.IntegrationTests`, `.ArchitectureTests`) com as referências da tabela "Referencia" de docs/arquitetura.md, o Domain sem código
- [X] T004 [P] Criar `docker-compose.yml` com `postgres:17.12-alpine` e `rabbitmq:4.4.1-management-alpine`, portas padrão, health check e credencial padrão de contêiner local, sem a API
- [X] T005 Rodar `dotnet build` na solução vazia e confirmar zero avisos

---

## Phase 2: Foundational (pré-requisitos que bloqueiam)

**Objetivo**: esqueleto da API e infraestrutura de teste de integração, de que todas as histórias dependem

**CRÍTICO**: nenhuma user story começa antes do fim desta fase

- [X] T006 Criar a interface de grupo de endpoints e o mapeamento de todos os grupos registrados na DI sob `/api` em `src/FiscalDocuments.Api/Endpoints/IEndpointGroup.cs` e `EndpointExtensions.cs`, e `src/FiscalDocuments.Api/Program.cs` com `public partial class Program` (research.md R8)
- [X] T007 [P] Criar `src/FiscalDocuments.Infrastructure/Persistence/FiscalDocumentsDbContext.cs` sem entidades e `src/FiscalDocuments.Infrastructure/DependencyInjection.cs` com `AddPersistence`
- [X] T008 [P] Criar `tests/FiscalDocuments.IntegrationTests/Infrastructure/TestEnvironment.cs` (`SetUpFixture` que sobe PostgreSQL e RabbitMQ por Testcontainers ou usa `FISCAL_TESTS_POSTGRES` e `FISCAL_TESTS_RABBITMQ`, e falha com mensagem clara sem nenhum dos dois) e `TestDatabase.cs` (cria e remove um banco `fiscal_tests_<guid>` por classe) (research.md R9)
- [X] T009 [P] Criar `tests/FiscalDocuments.IntegrationTests/Infrastructure/TestTokens.cs`, que gera uma chave de assinatura por execução e emite tokens com escopos como texto separado por espaço, como várias claims, expirado, de outro emissor e de outra audiência
- [X] T010 Criar `tests/FiscalDocuments.IntegrationTests/Infrastructure/ApiFactory.cs` (`WebApplicationFactory<Program>`) com banco de teste, configuração em memória, chave dos tokens de teste e ponto para registrar grupos de endpoints de prova (depende de T006 a T009)

**Checkpoint**: base pronta; a implementação das user stories pode começar

---

## Phase 3: User Story 1 - Acesso controlado e erros previsíveis (Priority: P1) MVP

**Meta**: só quem tem token válido com o escopo certo entra em `/api`, e todo erro do pipeline sai num formato único

**Teste independente**: com os endpoints de prova, chamar sem token, com token inválido, sem o escopo e com token correto, e conferir status e corpo

### Testes da User Story 1 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "001/FR-###")]` para cada requisito que cobre.
> Nesta história o vermelho é de compilação: os testes usam tipos que a implementação cria depois. O que vale é rodar, registrar a falha e só então implementar.

- [ ] T011 [P] [US1] Criar os endpoints de prova de `contracts/http.md` e seus comandos e handlers MediatR em `tests/FiscalDocuments.IntegrationTests/Probes/ProbeEndpoints.cs` e `ProbeCommands.cs` (apoio de teste, sem requisito próprio)
- [ ] T012 [P] [US1] Teste de unidade do handler de escopo em `tests/FiscalDocuments.UnitTests/Authentication/ScopeAuthorizationHandlerTests.cs`: escopo em texto separado por espaço, em várias claims, ausente, e com prefixo ou sufixo a mais; cobre FR-002, FR-003
- [ ] T013 [P] [US1] Teste de unidade de `Result` e `Error` em `tests/FiscalDocuments.UnitTests/Results/ResultTests.cs`: sucesso tem valor e falha tem erro, nunca os dois, e `Fields` só em erro de campo (`data-model.md` `Error.Fields`); cobre FR-008
- [ ] T014 [P] [US1] Teste de unidade do mapeamento em `tests/FiscalDocuments.UnitTests/Errors/ResultHttpMappingTests.cs`: cada valor de `ErrorType` vira o status de `contracts/http.md` e todo valor do enum tem linha; cobre FR-008
- [ ] T015 [P] [US1] Teste de integração de autenticação em `tests/FiscalDocuments.IntegrationTests/Authentication/AuthenticationTests.cs`: sem token, expirado, assinatura inválida, outro emissor, outra audiência e malformado dão 401; sem o escopo dá 403; com o escopo dá 200; escopos nos dois formatos; endpoint sem política exige autenticação (`data-model.md` `Token de acesso.scope`, `Token de acesso.iss`, `Token de acesso.aud` e `Token de acesso.exp`); cobre FR-001, FR-002, FR-003, FR-004, SC-001
- [ ] T016 [P] [US1] Teste de integração do formato de erro em `tests/FiscalDocuments.IntegrationTests/Errors/ErrorFormatTests.cs`: cada tipo de erro dos endpoints de prova e os 401, 403 e 404 do framework chegam em `application/problem+json` com `traceId` (`data-model.md` `Erro de resposta.traceId`); o 500 não traz `detail` nem pilha (`data-model.md` `Erro de resposta.detail`); o 400 de campos traz `errors`; cobre FR-006, FR-007, FR-008, SC-003
- [ ] T017 [P] [US1] Teste de integração de escopo declarado em `tests/FiscalDocuments.IntegrationTests/Authorization/EndpointScopeTests.cs`: percorre os endpoints registrados e falha para qualquer um de `/api` sem um dos quatro escopos; controle negativo com o endpoint de prova `unscoped`, que DEVE ser apontado; cobre FR-004, FR-005, SC-002
- [ ] T018 [US1] Rodar os testes T011 a T017 e confirmar que falham, guardando a saída da falha para o PR (princípio II)

### Implementação da User Story 1

- [ ] T019 [P] [US1] Criar `ErrorType` (oito valores de `data-model.md`), `Error` e `Result`/`Result<T>` em `src/FiscalDocuments.Application/Results/` conforme `data-model.md` `Error.Type`, `Error.Code`, `Error.Message`, `Error.Fields` e `ErrorType.valor`
- [ ] T020 [P] [US1] Criar `src/FiscalDocuments.Application/DependencyInjection.cs` com `AddApplication`, que registra o MediatR 12.5.0 sem handlers
- [ ] T021 [P] [US1] Criar as constantes dos quatro escopos, o requisito, o handler e o registro das políticas em `src/FiscalDocuments.Api/Authentication/` conforme `data-model.md` `Escopo.nome`, `Escopo.constante` e `Token de acesso.scope`
- [ ] T022 [US1] Configurar o JwtBearer (sem mapeamento de claims de entrada, `ValidIssuer` e `ValidAudiences` da seção `Authentication:Schemes:Bearer`, conforme `data-model.md` `Token de acesso.iss`, `Token de acesso.aud` e `Token de acesso.exp`), a política padrão e a `FallbackPolicy` que exigem autenticação em `src/FiscalDocuments.Api/Authentication/AuthenticationExtensions.cs` (depende de T021)
- [ ] T023 [P] [US1] Criar o mapeamento de `Error` para status e ProblemDetails, o handler do 500 sem detalhe e o registro de `AddProblemDetails` e `UseStatusCodePages` em `src/FiscalDocuments.Api/Errors/` conforme `data-model.md` `ErrorType.status`, `Erro de resposta.traceId`, `Erro de resposta.errors` e `Erro de resposta.detail` (depende de T019)
- [ ] T024 [US1] Criar a extensão `RequireScope` em `src/FiscalDocuments.Api/Endpoints/EndpointExtensions.cs` e ligar autenticação, autorização, erros e `AddApplication` em `src/FiscalDocuments.Api/Program.cs` (depende de T006, T020, T022, T023)
- [ ] T025 [US1] Rodar os testes T012 a T017 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: a User Story 1 funciona e é testável de forma independente

---

## Phase 4: User Story 2 - Operar a instalação com segurança (Priority: P2)

**Meta**: a API recusa configuração errada nomeando o item, informa vida e prontidão e prepara o banco sozinha, mesmo com dois processos

**Teste independente**: subir a API com cada item de configuração faltando, conferir as duas rotas de saúde com o banco no ar e fora, e subir duas instâncias juntas

### Testes da User Story 2 (obrigatórios, antes do código)

- [ ] T026 [P] [US2] Teste de unidade dos validadores em `tests/FiscalDocuments.UnitTests/Configuration/SettingsValidatorTests.cs`: string de conexão ausente ou inválida (`data-model.md` `Configuração.ConnectionStrings:FiscalDocuments`), emissor e audiência ausentes (`data-model.md` `Configuração.Authentication:Schemes:Bearer:ValidIssuer` e `Configuração.Authentication:Schemes:Bearer:ValidAudiences`), `Authority` exigida só fora de desenvolvimento (`data-model.md` `Configuração.Authentication:Schemes:Bearer:Authority`); a mensagem cita a chave e nunca o valor; cobre FR-012, FR-013
- [ ] T027 [P] [US2] Teste de integração de subida em `tests/FiscalDocuments.IntegrationTests/Startup/StartupConfigurationTests.cs`: para cada item obrigatório ausente ou inválido, a criação do host falha em até 10 segundos com a mensagem `Configuração inválida: <chave>: <regra>` de `contracts/configuracao.md` e nenhuma chamada é atendida; cobre FR-012, SC-005
- [ ] T028 [P] [US2] Teste de integração de saúde em `tests/FiscalDocuments.IntegrationTests/Health/HealthTests.cs`: vida 200 sem depender do banco; prontidão 200 com o banco no ar; prontidão 503 em até 5 segundos com o banco inalcançável e vida ainda 200; as duas sem token e com corpo só `Healthy` ou `Unhealthy`; cobre FR-009, FR-010, SC-004
- [ ] T029 [P] [US2] Teste de integração de migrations em `tests/FiscalDocuments.IntegrationTests/Persistence/MigrationTests.cs`: banco vazio fica com a migration `Fundacao` no histórico; duas instâncias da API no mesmo processo de teste subindo juntas contra o mesmo banco (o lock é do banco, então processos separados dariam o mesmo resultado), 20 repetições, deixam uma linha por migration e nenhuma falha; falha na migration impede a subida com o motivo e sem esquema pela metade (`data-model.md` `Versão do esquema do banco`); cobre FR-014, SC-006
- [ ] T030 [P] [US2] Teste de integração de segredos em `tests/FiscalDocuments.IntegrationTests/Security/SecretLeakTests.cs`: captura os logs e as respostas de uma chamada com token inválido e de uma subida com configuração inválida e falha se aparecer o token, a senha da conexão ou qualquer valor de chave; cobre FR-013
- [ ] T031 [US2] Rodar os testes T026 a T030 e confirmar que falham, guardando a saída da falha para o PR (princípio II)

### Implementação da User Story 2

- [ ] T032 [P] [US2] Criar as classes de opções do banco e do token e os validadores com `IValidateOptions` e `ValidateOnStart`, com a mensagem de `contracts/configuracao.md`, em `src/FiscalDocuments.Api/Configuration/` conforme `data-model.md` `Configuração.ConnectionStrings:FiscalDocuments`, `Configuração.Authentication:Schemes:Bearer:ValidIssuer`, `Configuração.Authentication:Schemes:Bearer:ValidAudiences` e `Configuração.Authentication:Schemes:Bearer:Authority`
- [ ] T033 [P] [US2] Gerar a migration `Fundacao` vazia com `dotnet ef migrations add Fundacao --project src/FiscalDocuments.Infrastructure --startup-project src/FiscalDocuments.Api` e conferir que o modelo está vazio, em `src/FiscalDocuments.Infrastructure/Persistence/Migrations/` conforme `data-model.md` `Versão do esquema do banco.migration` e `Versão do esquema do banco.efeito`
- [ ] T034 [P] [US2] Criar `DatabaseHealthCheck` com limite de 3 segundos em `src/FiscalDocuments.Infrastructure/Health/DatabaseHealthCheck.cs`
- [ ] T035 [US2] Mapear `/health/live` (sem verificações) e `/health/ready` (com `DatabaseHealthCheck`), anônimos e com corpo em texto simples, em `src/FiscalDocuments.Api/Health/HealthEndpoints.cs` (depende de T034)
- [ ] T036 [US2] Ligar as opções validadas, `AddPersistence`, as rotas de saúde e `MigrateAsync` antes de `app.Run()` em `src/FiscalDocuments.Api/Program.cs` conforme `data-model.md` `Versão do esquema do banco.migration`, e criar `appsettings.json`, `appsettings.Development.json` (credencial padrão do contêiner local) e `Properties/launchSettings.json` na porta 5080 (depende de T032, T033, T035)
- [ ] T037 [US2] Rodar os testes T026 a T030 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: as User Stories 1 e 2 funcionam, cada uma de forma independente

---

## Phase 5: User Story 3 - Documentação navegável da API (Priority: P2)

**Meta**: quem integra navega pela descrição da API em desenvolvimento, e só nele

**Teste independente**: subir a API em desenvolvimento e em outro ambiente e conferir onde a descrição e a tela respondem

### Testes da User Story 3 (obrigatórios, antes do código)

- [ ] T038 [P] [US3] Teste de integração de OpenAPI em `tests/FiscalDocuments.IntegrationTests/OpenApi/OpenApiTests.cs`: em desenvolvimento, `/openapi/v1.json` e `/scalar` respondem 200 sem token, o documento declara o esquema Bearer e lista os endpoints de prova; em produção, os dois respondem 404 em ProblemDetails; cobre FR-011
- [ ] T039 [US3] Rodar o teste T038 e confirmar que falha, guardando a saída da falha para o PR (princípio II)

### Implementação da User Story 3

- [ ] T040 [P] [US3] Criar o transformador do esquema Bearer em `src/FiscalDocuments.Api/OpenApi/BearerSecuritySchemeTransformer.cs`
- [ ] T041 [US3] Registrar `AddOpenApi` e, só em desenvolvimento, `MapOpenApi` e `MapScalarApiReference` anônimos em `src/FiscalDocuments.Api/Program.cs` (depende de T040)
- [ ] T042 [US3] Rodar o teste T038 e confirmar que passa sem alterá-lo

**Checkpoint**: as User Stories 1 a 3 funcionam, cada uma de forma independente

---

## Phase 6: User Story 4 - Desenvolver e testar localmente, com ou sem Docker (Priority: P2)

**Meta**: quem desenvolve roda a API e a suíte com Docker ou sem ele, e a regra de camadas é verificada

**Teste independente**: seguir só o README em uma máquina com Docker e em outra sem, e rodar a API e todos os testes

### Testes da User Story 4 (obrigatórios, antes do código)

- [ ] T043 [P] [US4] Teste de fumaça do broker em `tests/FiscalDocuments.IntegrationTests/Environment/BrokerSmokeTests.cs`: conecta ao RabbitMQ do ambiente de teste, abre e fecha um canal; cobre FR-015, FR-016
- [ ] T044 [P] [US4] Teste do ambiente em `tests/FiscalDocuments.IntegrationTests/Environment/TestEnvironmentTests.cs`: o banco de cada classe é `fiscal_tests_*` e nunca o banco de desenvolvimento, a chave dos tokens muda a cada execução e nada vem de `user-secrets`; cobre FR-016
- [ ] T045 [P] [US4] Teste de arquitetura em `tests/FiscalDocuments.ArchitectureTests/LayerRulesTests.cs`: referências entre projetos conforme a tabela "Referencia", Application sem ASP.NET Core, EF Core, Npgsql e RabbitMQ, Domain sem pacote externo, Api e Worker sem referência entre si; cada regra com um controle negativo que a aplica a um assembly que a viola e espera falha; cobre FR-018
- [ ] T046 [US4] Rodar os testes T043 a T045 e confirmar que falham, guardando a saída da falha para o PR (princípio II)

### Implementação da User Story 4

- [ ] T047 [US4] Escrever a seção "Como rodar" do `README.md` com os títulos `## Com Docker` e `## Sem Docker`, os comandos de `quickstart.md`, o `user-secrets`, as duas variáveis de teste e o uso do `dotnet user-jwts`
- [ ] T048 [US4] Criar `specs/001-fundacao/verificacoes.txt` com as linhas do FR-015 (confere os dois títulos e os comandos no README) e do FR-017 (confere ao menos um `[Test` nos projetos de unidade e de integração), conforme `contracts/rastreabilidade.md`
- [ ] T049 [US4] Rodar os testes T043 a T045 com Docker e repetir T043 e T044 com as variáveis `FISCAL_TESTS_POSTGRES` e `FISCAL_TESTS_RABBITMQ` apontando para serviços locais, confirmando que passam sem alterá-los

**Checkpoint**: as User Stories 1 a 4 funcionam, cada uma de forma independente

---

## Phase 7: User Story 5 - Integração contínua que protege a main (Priority: P3)

**Meta**: todo PR passa por build sem avisos, testes, formato, vulnerabilidades, rastreabilidade, versões e licenças, e a `main` só aceita com o CI verde

**Teste independente**: abrir um PR com cada defeito plantado e conferir que o CI o recusa

### Testes da User Story 5 (obrigatórios, antes do código)

- [ ] T050 [P] [US5] Teste de unidade do script em `tests/FiscalDocuments.UnitTests/Tools/TraceabilityScriptTests.cs`: executa `dotnet run tools/rastreabilidade.cs -- --raiz <pasta de exemplo>` contra diretórios temporários e confere FR sem evidência, evidência de FR inexistente, identificador sem número de feature, verificação declarada que falha e que passa, e marcador de carga; cobre FR-020
- [ ] T051 [P] [US5] Teste de política de dependências em `tests/FiscalDocuments.ArchitectureTests/DependencyPolicyTests.cs`: todo pacote de `Directory.Packages.props` e todo transitivo restaurado tem versão exata, aparece em `docs/dependencias.md` e tem licença aprovada lida do nuspec (aceita `OR` com uma alternativa aprovada e a declaração de `docs/dependencias.md` quando o nuspec não traz expressão); `global.json` fixa o SDK; controles negativos com um nuspec de licença não aprovada e uma versão flutuante; cobre FR-021, FR-022
- [ ] T052 [US5] Rodar os testes T050 e T051 e confirmar que falham, guardando a saída da falha para o PR (princípio II)

### Implementação da User Story 5

- [ ] T053 [US5] Criar `tools/rastreabilidade.cs` conforme `contracts/rastreabilidade.md`, com `--raiz` e `--executar-verificacoes`
- [ ] T054 [P] [US5] Criar `docs/dependencias.md` com pacotes, versões, licenças, as famílias `Microsoft.*` e `System.*` e as ferramentas externas à parte (PostgreSQL, RabbitMQ, k6), e a declaração de licença do `NetArchTest.Rules`
- [ ] T055 [P] [US5] Criar `.github/workflows/ci.yml` com o job `ci` e as oito etapas de research.md R12, em `pull_request` e em `push` na `main`, com `permissions: contents: read` e as ações em versão exata
- [ ] T056 [US5] Acrescentar ao `specs/001-fundacao/verificacoes.txt` as linhas do FR-013 (varredura do repositório por padrões de senha e de chave, ignorando as credenciais padrão do contêiner local), do FR-019 (confere no workflow as etapas de build, teste, format, auditoria e rastreabilidade) e do FR-023 (consulta a regra da `main` pela API de rulesets e confere o check `ci`) (depende de T048, T055)
- [ ] T057 [US5] Rodar os testes T050 e T051 e confirmar que passam sem alterá-los
- [ ] T058 [US5] Abrir o PR da feature como rascunho (draft), esperar o job `ci` rodar uma vez e confirmar que todas as etapas passam, exceto a verificação do FR-023, que ainda não tem a regra (esperado)
- [ ] T059 [US5] **Gate humano**: pedir à pessoa a aprovação explícita para acrescentar o check `ci` ao ruleset "Proteger a main" (id 28366875), aplicar com `gh api` só depois da aprovação, rodar o CI de novo e confirmar a verificação do FR-023 verde. Registrar a aprovação em `docs/estudo-de-caso/intervencoes.md`
- [ ] T060 [US5] Em branches descartáveis, plantar um defeito por vez (aviso de build, código fora do formato, pacote com vulnerabilidade conhecida, FR sem evidência, pacote com licença não aprovada), abrir um PR de cada um e confirmar que o `ci` fica vermelho na etapa certa; fechar os PRs sem merge; cobre SC-009
- [ ] T061 [US5] Confirmar que um PR com o `ci` reprovado fica com o merge bloqueado (`gh pr view <n> --json mergeStateStatus` deve dar `BLOCKED`); cobre SC-010

**Checkpoint**: todas as user stories funcionam de forma independente

---

## Phase 8: Polish & Cross-Cutting Concerns (acabamento e itens transversais)

**Objetivo**: documentos e registros que acompanham a feature

- [ ] T062 [P] Emendar `.specify/memory/constitution.md` para a versão 1.1.0 (MINOR): princípio II aceita o comando de verificação declarado como terceira evidência, a verificação do princípio VII passa a dizer que o PR não sai de rascunho sem as saídas, e a data de última emenda; preparar o relatório de impacto para a descrição do PR
- [ ] T063 [P] Atualizar `docs/arquitetura.md`: estrutura com `tools/`, `.github/workflows/ci.yml`, `docs/dependencias.md` e `docker-compose.yml`, e a convenção do grupo de endpoints, conforme a seção Descobertas do plano
- [ ] T064 [P] Ratificar os ADRs 5, 18 e 20 (parte da API): status "Aceito"; ADR 5 com o erro 429 e sem o behavior de log; ADR 18 com a exceção dos contêineres locais; ADR 20 com o limite de 3 segundos e o corpo em texto simples. Ajustar o ADR 21 para licença com `OR` e licença declarada em `docs/dependencias.md`
- [ ] T065 [P] Atualizar o `ROADMAP.md` (situação da 001) e o `README.md` (tabela de situação)
- [ ] T066 [P] Acrescentar a linha da 001 em `docs/estudo-de-caso/metricas.md` e as intervenções e prompts da feature em `docs/estudo-de-caso/`
- [ ] T067 Executar a validação de `quickstart.md` passo a passo e registrar os tempos medidos de SC-007 (clone até a suíte rodando) e SC-008 (suíte inteira), sem Docker e com Docker

---

## Phase 9: Validation (validação final, fixa)

**Objetivo**: provar com a saída real dos comandos que a feature está pronta para o PR. Se o /speckit-converge acrescentar uma fase de Convergence, rode estas tarefas de novo depois dela.

- [ ] T068 Rodar `dotnet build` e confirmar zero avisos e zero erros
- [ ] T069 Rodar `dotnet test` e confirmar que todos os testes passam
- [ ] T070 Rodar `dotnet run tools/rastreabilidade.cs` e confirmar que todo FR da spec tem evidência (constitution, princípio II)
- [ ] T071 Rodar `dotnet format --verify-no-changes` e confirmar que não há mudança
- [ ] T072 Rodar `dotnet list package --vulnerable --include-transitive` e confirmar que não há pacote vulnerável
- [ ] T073 Confirmar que a CI está verde no PR, inclusive a verificação do FR-023
- [ ] T074 Colar na descrição do PR as saídas reais de T068 a T072 e o link do CI verde, marcar o PR como pronto para revisão e avisar a pessoa, que faz o merge (gate 3)

---

## Dependências e ordem de execução

### Dependências entre fases

- **Setup (Phase 1)**: sem dependências
- **Foundational (Phase 2)**: depende do Setup; BLOQUEIA todas as user stories
- **User Stories (Phase 3 a 7)**: todas dependem da fase Foundational
  - US1 vem primeiro: as demais usam a autenticação, o formato de erro e os endpoints de prova que ela cria
  - US2 e US3 mexem no mesmo `Program.cs` da US1, então seguem depois dela, em sequência
  - US4 e US5 só dependem da Foundational e podem andar em paralelo com US2 e US3, tocando em arquivos diferentes
- **Polish (Phase 8)**: depende de todas as user stories
- **Validation (Phase 9)**: depende de todas as anteriores, inclusive Convergence

### Dependências entre user stories

- **US1 (P1)**: começa depois da Foundational
- **US2 (P2)**: depende do `Program.cs` e da autenticação da US1 (T024)
- **US3 (P2)**: depende do `Program.cs` da US1 (T024) e dos endpoints de prova (T011)
- **US4 (P2)**: independente; T049 usa o que US1 e US2 já fizeram
- **US5 (P3)**: independente na implementação; T058 e T059 só fazem sentido com o código das outras histórias na branch

### Dentro de cada user story

- Os testes são escritos primeiro e DEVEM falhar antes da implementação
- Tipos antes de handlers, handlers antes de endpoints
- A história termina com os testes dela passando, sem nenhum teste alterado para passar

### Oportunidades de paralelismo

- Setup: T004 corre ao lado de T001 a T003
- Foundational: T007, T008 e T009 em paralelo, T010 depois
- US1: os testes T011 a T017 em paralelo; T019, T020, T021 e T023 em paralelo
- US2: os testes T026 a T030 em paralelo; T032, T033 e T034 em paralelo
- US4 e US5 em paralelo com US2 e US3, por serem arquivos diferentes
- Polish: T062 a T066 em paralelo

---

## Exemplo de paralelismo: User Story 1

```bash
# Escrever juntos os testes da User Story 1:
Task: "Teste de unidade do handler de escopo em tests/FiscalDocuments.UnitTests/Authentication/ScopeAuthorizationHandlerTests.cs; cobre FR-002, FR-003"
Task: "Teste de integração de autenticação em tests/FiscalDocuments.IntegrationTests/Authentication/AuthenticationTests.cs; cobre FR-001, FR-002, FR-003, FR-004, SC-001"
Task: "Teste de integração do formato de erro em tests/FiscalDocuments.IntegrationTests/Errors/ErrorFormatTests.cs; cobre FR-006, FR-007, FR-008, SC-003"

# Criar juntas as partes independentes da User Story 1:
Task: "Criar ErrorType, Error e Result em src/FiscalDocuments.Application/Results/"
Task: "Criar escopos, requisito e handler em src/FiscalDocuments.Api/Authentication/"
```

---

## Estratégia de implementação

### MVP primeiro (só a User Story 1)

1. Concluir a Phase 1: Setup
2. Concluir a Phase 2: Foundational
3. Concluir a Phase 3: User Story 1
4. PARAR e VALIDAR: acesso controlado e formato de erro funcionando com os endpoints de prova

### Entrega incremental

1. Setup + Foundational → base pronta
2. US1 → testar → MVP
3. US2 → testar (configuração, saúde e migrations)
4. US3 → testar (OpenAPI)
5. US4 e US5 → testar (ambiente, camadas, CI)
6. O PR abre com a US5 já no lugar, para o CI rodar sobre tudo

---

## Notas

- Tarefas [P] = arquivos diferentes, sem dependências
- O rótulo [Story] liga a tarefa à user story, para rastreabilidade
- Confirme que os testes falham antes de implementar
- Não altere um teste existente para fazer a implementação passar; se o teste está errado, mude a spec primeiro
- Faça commit após cada tarefa ou grupo lógico, em português, com a atribuição de IA
- O merge do PR é da pessoa. O gate da T059 muda a configuração do repositório e exige aprovação explícita
