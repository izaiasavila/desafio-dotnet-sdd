# Pesquisa: Fundação

Decisões da Phase 0. Cada uma diz o que foi escolhido, por quê e o que foi descartado. Nenhuma dúvida ficou aberta. Versões e licenças foram conferidas em 2026-11-30 no índice do NuGet (`api.nuget.org`), no Docker Hub e nas releases do GitHub.

## R1. Pacotes, versões e licenças

**Decisão**: fixar estas versões em `Directory.Packages.props`, com `CentralPackageTransitivePinningEnabled`.

| Pacote | Versão | Licença no nuspec | Projeto |
|---|---|---|---|
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.15 | MIT | Api |
| Microsoft.AspNetCore.OpenApi | 10.0.15 | MIT | Api |
| Scalar.AspNetCore | 3.3.0 | MIT | Api |
| Microsoft.EntityFrameworkCore | 10.0.15 | MIT | Infrastructure |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | PostgreSQL | Infrastructure |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 | MIT | Infrastructure, só em tempo de design |
| MediatR | 12.5.0 | Apache-2.0 | Application |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.15 | MIT | IntegrationTests |
| RabbitMQ.Client | 7.2.2 | Apache-2.0 OR MPL-2.0 | IntegrationTests, só para provar o broker |
| Testcontainers, .PostgreSql, .RabbitMq | 4.17.0 | MIT | IntegrationTests |
| NUnit | 4.6.1 | MIT | todos os testes |
| NUnit3TestAdapter | 6.3.1 | MIT | todos os testes |
| NUnit.Analyzers | 4.15.0 | MIT | todos os testes |
| Microsoft.NET.Test.Sdk | 18.12.0 | MIT | todos os testes |
| FluentAssertions | 7.2.2 | Apache-2.0 | todos os testes |
| NSubstitute | 6.2.0 | BSD-3-Clause | UnitTests |
| NetArchTest.Rules | 1.3.2 | sem licença no nuspec | ArchitectureTests |

**Por quê**: os pacotes `Microsoft.*` seguem o runtime instalado, 10.0.15. As versões 11.0.0 existem, mas são prévias e não entram. O `MediatR` 12.5.0 e o `FluentAssertions` 7.2.2 são as últimas versões com licença Apache-2.0 (ADR 5, ADR 21). O NUnit 5.0.0 já existe. Fica na 4.6.1 porque nenhuma feature precisa da 5 e a compatibilidade do adaptador e dos analyzers com ela não foi conferida.

**Ressalvas que viram regra do teste de licenças**:
- `RabbitMQ.Client` declara `Apache-2.0 OR MPL-2.0`. Uma expressão com `OR` passa se uma das alternativas está na lista aprovada.
- `NetArchTest.Rules` não declara licença no pacote. O repositório dele é MIT. A licença vai declarada em `docs/dependencias.md`, que o teste aceita quando o nuspec não traz expressão.
- Transitivos do Testcontainers (Docker.DotNet.Enhanced, SSH.NET, SharpZipLib, BouncyCastle.Cryptography) e do Castle.Core, todos conferidos, estão em MIT ou Apache-2.0.

**Descartado**: `AspNetCore.HealthChecks.NpgSql` (Apache-2.0). Um health check do banco com `Database.CanConnectAsync` cabe em 20 linhas e evita um pacote (princípio V). `coverlet.collector`: nenhum requisito pede cobertura.

## R2. Autenticação e escopos

**Decisão**:
- `AddJwtBearer` com `MapInboundClaims = false`, para a claim `scope` chegar como veio.
- Um requisito de autorização por escopo, com um handler que junta todas as claims `scope`, separa cada uma por espaço e confere se o escopo exigido está no conjunto, por igualdade exata.
- Uma política por escopo, com o nome do próprio escopo, registrada a partir de uma lista fixa dos quatro.
- `FallbackPolicy` e `DefaultPolicy` exigem usuário autenticado. Health, OpenAPI e Scalar usam `AllowAnonymous()` explícito.
- A configuração do token fica na seção `Authentication:Schemes:Bearer`, a mesma que o `dotnet user-jwts` escreve (`ValidIssuer`, `ValidAudiences` e a chave de assinatura no user-secrets). Fora de desenvolvimento, `Authority` também é obrigatória.

**Por quê**: o `user-jwts` gera várias claims `scope`, e um provedor OAuth emite uma só, com espaços (ADR 13). Tratar os dois formatos num handler cobre os dois. Reaproveitar a seção do `user-jwts` evita uma segunda configuração só para desenvolvimento.

**Descartado**: `IClaimsTransformation` para expandir os escopos (roda em toda requisição, inclusive anônima); `RequireClaim("scope", ...)` (não separa o texto por espaço).

## R3. Formato único de erro

**Decisão**:
- `AddProblemDetails` com `CustomizeProblemDetails` garantindo `traceId`.
- `UseStatusCodePages` formata as respostas vazias de 401, 403, 404 e 429 geradas pelo framework.
- Um `IExceptionHandler` responde 500 com título genérico e sem `detail`, e registra a exceção só no log do servidor.
- Os erros esperados chegam como `Result` falho, e um único mapeamento na Api traduz o tipo de erro em status e ProblemDetails. O 400 de campos usa `errors` por campo.

**Tipos de erro e status**: pedido mal formado 400, não encontrado 404, excluído 410, conflito 409, versão antiga 412, conteúdo não aceito 422, precondição ausente 428, limite excedido 429. O 413 e o 415 ficam para a 002.

**Por quê**: o ASP.NET Core 10 já escreve ProblemDetails por `IProblemDetailsService`. O que faltava era um ponto só para o mapeamento (FR-008) e um handler para o 500.

**Descartado**: capturar exceção como controle de fluxo; um middleware próprio de erro.

## R4. Saúde

**Decisão**: `/health/live` sem verificações (200 enquanto o processo roda) e `/health/ready` com uma verificação do banco. A verificação abre a conexão com o `DbContext` e usa um cancelamento de 3 segundos. O corpo da resposta é só `Healthy` ou `Unhealthy`, em texto simples, sem detalhe. Os dois são anônimos.

**Por quê**: 3 segundos de limite deixam folga para o critério de 5 segundos do SC-004. Texto simples evita expor o motivo da falha (FR-009).

## R5. Migrations na subida

**Decisão**: `Database.MigrateAsync()` chamado em `Program.cs` antes de `app.Run()`. O EF Core 9 em diante pega um lock do banco antes de migrar, e o provedor do Npgsql implementa esse lock. A 001 cria uma migration `Fundacao` sem tabelas, para provar o mecanismo e a tabela de histórico. A ferramenta `dotnet-ef` vira ferramenta local fixada em `dotnet-tools.json`, na mesma versão do EF Core.

**Por quê**: chamar antes de `app.Run()` garante que nenhuma requisição chega antes do esquema. No `WebApplicationFactory`, esse trecho também roda, e o teste de concorrência sobe duas instâncias contra o mesmo banco, 20 vezes (SC-006), e confere uma linha só por migration na tabela de histórico.

**Descartado**: `IHostedService` de migração (a ordem de início em relação ao servidor não é garantida); migração por comando separado (exige um passo a mais de quem opera, contra o FR-014).

## R6. Validação da configuração

**Decisão**: duas classes de opções com `IValidateOptions<T>` e `ValidateOnStart`:
- banco: `ConnectionStrings:FiscalDocuments` presente e aceita pelo `NpgsqlConnectionStringBuilder`;
- token: `Authentication:Schemes:Bearer:ValidIssuer` e `ValidAudiences` presentes e, fora de desenvolvimento, `Authority`.

Cada falha cita o nome da chave e nunca o valor. A exceção de `ValidateOnStart` derruba o processo antes de o servidor aceitar chamadas.

**Por quê**: a mensagem padrão do `DataAnnotations` cita a propriedade, não a chave completa. Um validador próprio escreve o caminho da chave que quem opera precisa corrigir (FR-012, FR-013).

## R7. OpenAPI e Scalar

**Decisão**: `AddOpenApi()` com um transformador que declara o esquema Bearer, `MapOpenApi()` e `MapScalarApiReference()` só quando `IsDevelopment()`, ambos anônimos. O aceite confere que o documento é um OpenAPI válido e que lista o endpoint de prova registrado pelo teste, o que prova que ele lista os endpoints existentes.

**Por quê**: sem endpoint de negócio, o documento da 001 só tem `paths` com o que os testes registram. O esquema Bearer deixa o Scalar aceitar o token desde já.

## R8. Como as features registram endpoints

**Decisão**: cada recurso implementa uma interface pequena de grupo de endpoints, registrada na injeção de dependência. `Program.cs` mapeia todos os grupos registrados dentro de `/api`. Os testes registram os grupos de prova com `ConfigureTestServices`.

**Por quê**: os endpoints de prova precisam existir só nos testes (premissa da spec) e passar pelo mesmo pipeline real. Um ponto de extensão na DI faz isso sem código de teste na Api, e as features 002 a 004 usam o mesmo mecanismo, que já fica provado.

**Descartado**: `IStartupFilter` com `UseEndpoints` (mistura dois modelos de roteamento e dá avisos); descoberta de endpoints por reflexão (mais mágico que o necessário).

## R9. Infraestrutura de testes

**Decisão**:
- Um `SetUpFixture` no assembly de integração sobe um PostgreSQL e um RabbitMQ por Testcontainers. Se as variáveis `FISCAL_TESTS_POSTGRES` e `FISCAL_TESTS_RABBITMQ` existem, usa os serviços locais indicados e não toca no Docker.
- Cada classe de teste que precisa de banco cria um banco próprio no servidor (`CREATE DATABASE`) e o remove no fim.
- Sem Docker e sem variável, a suíte falha com uma mensagem que diz o que configurar. Nunca pula teste em silêncio.
- O broker só tem um teste de fumaça (conecta, abre canal, fecha), para provar o ambiente que a 004 vai usar.
- Tokens e chaves de assinatura são gerados em cada execução e entram por `ConfigureTestServices`.

**Imagens**: `postgres:17.12-alpine` e `rabbitmq:4.4.1-management-alpine`, ambas conferidas no Docker Hub.

**Por quê**: um contêiner por assembly mantém a suíte abaixo dos 5 minutos do SC-008. Banco por classe isola os testes de migration sem recriar o contêiner.

## R10. Testes de arquitetura

**Decisão**: duas famílias de regra.
- Referências entre projetos: compara `GetReferencedAssemblies()` de cada assembly com a tabela "Referencia" de `docs/arquitetura.md`.
- Dependências proibidas: NetArchTest sobre os namespaces (`Application` sem `Microsoft.AspNetCore`, `Microsoft.EntityFrameworkCore`, `Npgsql` e `RabbitMQ`; `Domain` só com `System`).
- Controle negativo: cada regra também roda contra um assembly que a viola de propósito (por exemplo, a regra da Application aplicada à Infrastructure) e espera falha. Isso prova os cenários 4 e 5 da User Story 4.

**Por quê**: sem o controle negativo, uma regra que nunca falha passaria despercebida, principalmente com o Domain vazio.

## R11. Rastreabilidade

**Decisão**: um aplicativo C# de arquivo único, `tools/rastreabilidade.cs`, executado por `dotnet run tools/rastreabilidade.cs`. Ele:
1. lê os FR de `specs/*/spec.md`;
2. procura `[Property("Requisito", "NNN/FR-xxx")]` em `tests/**/*.cs` e `Requisito: NNN/FR-xxx` em `tests/load/*.js`;
3. lê os comandos declarados em `specs/*/verificacoes.txt`;
4. falha, listando os FR sem evidência e as evidências de FR que não existe.

Com `--executar-verificacoes`, também roda os comandos declarados e falha se algum sair com código diferente de zero. Quem desenvolve a usa na validação final da feature. O formato está em `contracts/rastreabilidade.md`.

**Por quê**: o SDK 10 roda arquivo `.cs` direto, sem projeto, sem solução e sem ferramenta a mais para instalar. Testes de unidade chamam o script contra diretórios de exemplo para provar os casos de falha. Um arquivo de texto de duas colunas evita parser de JSON ou YAML.

**Descartado**: script em bash (não roda no Windows); projeto de ferramenta na solução (mais um projeto fora de `docs/arquitetura.md`, com formatação e auditoria próprias).

**Risco**: arquivos `.cs` soltos podem herdar `Directory.Build.props`. Se isso atrapalhar, o script declara as próprias propriedades. A implementação confere e registra no PR.

## R12. Sem CI em GitHub Actions

**Decisão**: a feature não traz workflow de CI nem exige um check na `main`. O enunciado não pede CI, e a conta do GitHub não tem Actions. O ruleset "Proteger a main" continua como está (só PR, merge commit, sem force push).

As verificações viram comandos que quem desenvolve roda, e as saídas reais vão para a descrição do PR (constitution, princípio VII):
1. `dotnet build`, que já falha em aviso (`TreatWarningsAsErrors`);
2. `dotnet test`, que inclui a política de versões e licenças (FR-021, FR-022);
3. `dotnet format --verify-no-changes`;
4. `dotnet list package --vulnerable --include-transitive`, que sai com código 0 mesmo com achados: a pessoa lê o resultado. O `NuGetAudit` com `TreatWarningsAsErrors` já barra o restore (ADR 21);
5. `dotnet run tools/rastreabilidade.cs -- --executar-verificacoes`.

**Por quê**: o enunciado e o plano aprovado divergiam. O plano aceitou "CI" como sugestão (tabela de avaliação, linha 22) e como regra ("CI obrigatória", linha 107), sem conferir o enunciado. Aplicando o princípio V (KISS e YAGNI), o que o enunciado não pede e o ambiente não suporta sai.

**Descartado**: CI local que publica um status no commit pela API do GitHub. Seria um CI autodeclarado, sem a independência que justifica um CI.

**Efeito nos documentos**: FR-019, FR-023, SC-009 e SC-010 saíram da spec. Constitution, ADR 21, ROADMAP e arquitetura deixam de citar o CI.

## R13. Ambiente local

**Decisão**: `docker-compose.yml` com PostgreSQL e RabbitMQ nas imagens fixadas de R9, com health check e portas padrão. O compose não roda a API e não tem chave. Sem Docker, a pessoa instala os dois, usa o `user-secrets` para a conexão e, nos testes, as duas variáveis de R9. O passo a passo vai no README, seção "Como rodar", com as duas rotas lado a lado. O FR-015 é verificado por um comando de `verificacoes.txt` que confere as seções e os comandos no README.

## R14. Ajuste dos tempos da spec

Mantidos os da spec: prontidão 503 em até 5 s (a verificação tem 3 s de limite), configuração inválida derruba a API em até 10 s (a validação roda antes do servidor), suíte em até 5 min (contêiner único por assembly) e clone até a suíte rodando em até 15 min (SC-007). A medição real entra no PR.
