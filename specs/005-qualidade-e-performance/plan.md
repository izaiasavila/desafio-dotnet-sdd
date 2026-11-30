# Plano de implementação: Qualidade e performance

**Branch**: `005-qualidade-e-performance` | **Data**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Entrada**: especificação da feature em `/specs/005-qualidade-e-performance/spec.md`

**Nota**: este plano foi preenchido pelo comando `/speckit-plan`.

## Resumo

A feature mede o desempenho que a arquitetura prometeu e fecha a qualidade antes da entrega. Um comando (`tests/load/rodar.sh`) recria um ambiente de carga próprio no PostgreSQL e no RabbitMQ do Docker Compose, carrega cerca de 100 mil documentos fictícios pelo próprio caso de uso de envio, sobe duas APIs em Release e dois Workers, roda os cinco cenários com k6 e, no fim, confere pela API que todo documento aceito durante a carga entrou no resumo uma vez só. A ferramenta de rastreabilidade passa a gerar e conferir a matriz requisito → prova. A auditoria das dependências fica registrada e `docs/dependencias.md` passa a listar as imagens e as ferramentas fora dos pacotes. E os seis ajustes da revisão externa entram com teste: 415 para todo envio que não é `multipart/form-data`, o envio descrito no OpenAPI, 400 para parâmetro de consulta desconhecido na lista e no resumo, o teste da chave de busca depois de reiniciar a API, as portas do Compose só em `127.0.0.1` e o README.

## Referências lidas

- `docs/desafio.md`: O1, e E1 a E5 para o README.
- `.specify/memory/constitution.md`: versão 1.1.0, em especial o princípio II (evidência por script de carga e por verificação declarada).
- `docs/arquitetura.md`: Stack, Camadas, Contrato público, Segurança, Erros, Concorrência e integridade, Limites de desempenho, Testes.
- `ROADMAP.md`: feature 005-qualidade-e-performance, com os ajustes da intervenção 24.
- `docs/adr/`: ADR 4, 6, 8, 13, 16, 17, 18, 20 e 21.
- `specs/001-fundacao` a `specs/004-processamento-assincrono`: contratos HTTP, `verificacoes.txt`, a ferramenta de rastreabilidade e o apoio de teste (`ApiFactory`, `TestTokens`, `TestDatabase`).

## Technical Context

Contexto técnico.

**Linguagem/versão**: C# no .NET 10, SDK fixado em `global.json`; JavaScript para os scripts do k6; Bash para o comando da carga

**Dependências principais**: as das features anteriores. Nenhum pacote NuGet novo. O k6 roda pela imagem `grafana/k6:1.4.2`, ou pelo `k6` instalado na máquina quando existe

**Armazenamento**: PostgreSQL. Nenhuma migration prevista: a carga mede primeiro. Se um p95 passar do limite, a correção (índice ou consulta) é decidida na implementação com a medição na mão, vira uma migration `AjustesDeDesempenho` e entra na evidência. A carga usa um banco próprio, `fiscal_documents_carga`, no PostgreSQL do Compose

**Mensageria**: RabbitMQ do Compose, num vhost próprio, `carga`, recriado a cada execução, com o prefixo `carga`

**Testes**: NUnit, FluentAssertions, Testcontainers, como nas features anteriores; k6 para a carga, fora do `dotnet test`

**Plataforma alvo**: macOS e Linux para a carga (Bash e Docker); a API, o Worker e a suíte continuam em Linux, macOS e Windows

**Tipo de projeto**: web-service e processo em segundo plano, mais uma ferramenta de massa inicial e scripts de carga

**Metas de desempenho**: as de `docs/arquitetura.md`, Limites de desempenho: p95 de 100 ms no envio, 200 ms na listagem e 50 ms no detalhe, no resumo e no download, com no máximo 1% de erro por cenário

**Restrições**: chaves, chave de assinatura dos tokens e tokens gerados a cada execução, nunca gravados em arquivo do repositório, em log ou na evidência; a carga não toca o banco nem as filas de desenvolvimento; nenhum dado pessoal real na massa

**Escala/escopo**: 1 projeto novo de apoio (`tests/FiscalDocuments.LoadSeed`), 1 comando de carga, 2 scripts k6, 1 filtro de endpoint, 1 transformador de OpenAPI, 1 ADR novo, 1 arquivo de matriz gerado

## Constitution Check

Verificação da constitution.

*GATE: precisa passar antes da pesquisa da Phase 0. Reavalie depois do design da Phase 1.*

| Princípio | Como esta feature cumpre | Status |
|-----------|--------------------------|--------|
| I. Especificação primeiro | Todo FR cita a origem (O1, arquitetura, intervenção 24, ADR). Fora do escopo ficam limite compartilhado, alertas, detecção de troca da chave de busca e carga fora do ambiente local | Passa |
| II. Teste primeiro e rastreabilidade | Os ajustes de contrato e a massa inicial têm testes NUnit escritos antes do código, com o vermelho registrado. Os FR da carga têm o comentário `Requisito: 005/FR-xxx` no script k6 que os mede, com o limite que faz o script falhar. O que não cabe num teste (Compose, README, condições do comando, auditoria) tem verificação declarada | Passa |
| III. Segurança desde o desenho | O 400 de parâmetro desconhecido não repete nome nem valor; a carga gera as próprias chaves e tokens e não os grava; a massa é fictícia; as portas do Compose ficam em `127.0.0.1`; a evidência é varrida contra token e nome de usuário | Passa |
| IV. Camadas com inversão de dependência | O filtro de parâmetros e o transformador do OpenAPI ficam na Api; a massa usa o caso de uso `ReceiveDocument` da Application, sem SQL próprio para os documentos | Passa |
| V. Simplicidade | Nenhum pacote novo. A massa passa pelo caso de uso real em vez de um gerador de linhas que duplicaria cifra, HMAC e mascaramento. Um comando Bash orquestra tudo, sem balanceador nem contêiner da API | Passa |
| VI. Concorrência e integridade | A prova de integridade roda com 2 APIs e 2 Workers sob carga, e compara o resumo com os documentos aceitos | Passa |
| VII. Evidência real | A saída do k6, a descrição da máquina e a auditoria vão para `evidencias/` como saíram; o PR traz build, testes, formato, auditoria e rastreabilidade | Passa |

Reavaliação depois do design da Phase 1: sem mudança. O desenho de `data-model.md` e de `contracts/` não acrescentou pacote nem processo; o único projeto novo é de apoio à carga e fica em `tests/`.

## Descobertas

| Descoberta | O que docs/arquitetura.md diz | Decisão proposta | ADR proposto |
|------------|-------------------------------|------------------|--------------|
| O 400 para parâmetro de consulta desconhecido vale para a lista e o resumo, mas é uma regra de contrato que os próximos endpoints com consulta também devem seguir | "Parâmetros, corpos e exemplos ficam na spec da feature" | Regra na seção Contrato público: endpoint com parâmetros de consulta recusa nome fora do contrato com 400 `consulta.parametro_desconhecido`, sem repetir o nome | ADR 22, "Recusar parâmetros de consulta desconhecidos" |
| A arquitetura deixa para a 005 "como carregar a massa inicial e como o k6 alcança as duas APIs" | Limites de desempenho | Massa pelo caso de uso real, num projeto de apoio em `tests/`; cada usuário virtual fica numa das duas APIs pelo número dele, sem balanceador (research R2 e R4) | nenhum: a arquitetura delegou ao plano. A seção Limites de desempenho passa a apontar para este plano |
| `tests/load` está previsto, mas a ferramenta de massa é um projeto .NET | Estrutura e tabela Testes | `tests/FiscalDocuments.LoadSeed/` entra na estrutura e na tabela Testes, referenciando só Application e Infrastructure | nenhum |
| O envio verifica `HasFormContentType`, que é verdadeiro também para `application/x-www-form-urlencoded`; por isso o formulário cai no 400 de arquivo ausente | "envio que não é multipart responde 415" (002/FR-018) | Conferir o tipo de mídia exato `multipart/form-data` antes de ler o corpo | nenhum: corrige o código para o contrato que já existe |
| Os testes de integração desligam o limite de envios (`RateLimiting:UploadsPerMinute` 100000), e a carga precisa do limite real | ADR 17 | A carga usa a configuração padrão (100 por minuto por cliente) e controla o ritmo de cada usuário virtual | nenhum |
| A imagem do k6 tem licença AGPL-3.0 e a do RabbitMQ, MPL-2.0, fora da lista de licenças dos pacotes. O `DependencyPolicyTests` lê toda linha de tabela de `docs/dependencias.md` como se fosse um pacote | ADR 21 trata de pacotes | `docs/dependencias.md` ganha uma seção de imagens e ferramentas em lista com marcadores, e não em tabela, com versão e licença, dizendo que rodam como processos separados e não são ligadas nem distribuídas com o código | nenhum: o ADR 21 continua valendo só para pacotes |

## Project Structure

Estrutura do projeto.

### Documentação (desta feature)

```text
specs/005-qualidade-e-performance/
├── plan.md              # este arquivo
├── research.md          # Phase 0
├── data-model.md        # Phase 1: massa inicial, dados da carga e matriz
├── quickstart.md        # Phase 1: como validar a feature
├── contracts/
│   ├── http.md          # 415, OpenAPI do envio, 400 de parâmetro desconhecido
│   ├── carga.md         # o comando da carga: entradas, portas, saídas, códigos de saída
│   └── matriz.md        # formato da matriz requisito → prova
├── checklists/
├── verificacoes.txt     # verificações declaradas
├── evidencias/
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Código-fonte (raiz do repositório)

```text
src/FiscalDocuments.Api/
├── Documents/DocumentEndpoints.cs        # 415 pelo tipo de mídia exato; filtro de parâmetros na lista
├── Summaries/SummaryEndpoints.cs         # filtro de parâmetros no resumo
├── Endpoints/QueryParameterFilter.cs     # novo: recusa nome fora do contrato (ADR 22)
└── OpenApi/UploadOperationTransformer.cs # novo: corpo multipart e respostas do envio

tests/
├── FiscalDocuments.LoadSeed/             # novo: massa inicial pelo caso de uso de envio
│   ├── FiscalDocuments.LoadSeed.csproj   # referencia Application e Infrastructure
│   ├── Program.cs                        # semeia, marca o outbox como enviado e monta o resumo
│   └── MassGenerator.cs                  # XMLs fictícios a partir de uma semente
├── load/
│   ├── rodar.sh                          # o comando da carga (contrato em contracts/carga.md)
│   ├── cenarios.js                       # os cinco cenários e a integridade (Requisito: 005/FR-xxx)
│   └── lib/                              # token, XML do envio, distribuição entre as APIs
├── FiscalDocuments.IntegrationTests/
│   ├── Documents/UploadMediaTypeTests.cs, UploadOpenApiTests.cs, SearchKeyRestartTests.cs
│   ├── Documents/UnknownQueryParameterTests.cs, Summaries/UnknownQueryParameterTests.cs
│   └── Load/LoadSeedTests.cs
├── FiscalDocuments.UnitTests/
│   ├── Load/MassGeneratorTests.cs
│   └── Tools/TraceabilityMatrixTests.cs
└── FiscalDocuments.ArchitectureTests/LoadSeedRulesTests.cs, ExternalToolsListedTests.cs

# Os projetos de teste compilam MassGenerator.cs (e MassSeeder.cs, os de integração) do LoadSeed por Compile Include, como já
# fazem com tests/Shared/XmlSamples.cs: referenciar o projeto duplicaria NfeSample, CteSample e NfseSample.

tools/rastreabilidade.cs                  # --matriz e a conferência da matriz versionada
docs/matriz-requisitos.md                 # gerado
docs/dependencias.md, docs/arquitetura.md, docs/adr/0022-*.md, README.md, docker-compose.yml
specs/002-ingestao/contracts/http.md, specs/003-gerenciamento/contracts/http.md, specs/004-processamento-assincrono/contracts/http.md
```

**Decisão de estrutura**: segue `docs/arquitetura.md`. O único projeto novo é de apoio e fica em `tests/`; ele não entra em nenhum processo publicado.

## Complexity Tracking

Registro de complexidade.

> Preencha SOMENTE se a Constitution Check tiver exceções que precisam de justificativa

Nenhuma exceção.
