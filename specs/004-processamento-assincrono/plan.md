# Plano de implementação: Processamento assíncrono dos documentos

**Branch**: `004-processamento-assincrono` | **Data**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Entrada**: especificação da feature em `/specs/004-processamento-assincrono/spec.md`

**Nota**: este plano foi preenchido pelo comando `/speckit-plan`.

## Resumo

O sistema ganha o processo Worker. Ele publica no RabbitMQ os eventos que o outbox da 002 guarda, uma vez por documento, com confirmação do broker; consome o evento e soma o documento no resumo diário de forma idempotente, por uma inbox de identificadores; trata falhas com esperas crescentes em filas quorum, fila de erro e reprocessamento; reconecta sozinho ao broker; e expõe `/health/live` e `/health/ready`. A API ganha `GET /api/summaries`. A pesquisa ([research.md](research.md)) não acrescenta nenhum pacote: o `RabbitMQ.Client` 7.2.2 já está nas versões centrais, usado pelos testes, e passa a ser referenciado também pela `Infrastructure`. O desenho segue `docs/arquitetura.md` e os ADRs 9 a 12, 15, 18 e 20, e esta feature ratifica os ADRs 11 e 12 e a parte do Worker do ADR 20.

## Referências lidas

- `docs/desafio.md`: R3, R6, R7, R8, R9.
- `.specify/memory/constitution.md`: versão 1.1.0.
- `docs/arquitetura.md`: Visão geral, Stack, Camadas, Dados guardados, Contrato público, Evento, Segurança, Erros, Concorrência e integridade, Limites de desempenho, Testes.
- `ROADMAP.md`: feature 004-processamento-assincrono. Ratifica os ADRs 11 e 12 e o ADR 20 (Worker).
- `docs/adr/`: ADR 4, 5, 9, 10, 11, 12, 13, 15, 16, 18, 20 e 21.
- `specs/001-fundacao`, `specs/002-ingestao` e `specs/003-gerenciamento`: o que já existe (outbox, evento, escopos, migrations, saúde).

## Technical Context

Contexto técnico.

Fonte: `docs/arquitetura.md`, seção "Stack", e [research.md](research.md).

**Linguagem/versão**: C# no .NET 10, SDK fixado em `global.json`

**Dependências principais**: as das features anteriores. Nenhum pacote novo: `RabbitMQ.Client` 7.2.2 (Apache-2.0 OR MPL-2.0) já consta em `Directory.Packages.props` e em `docs/dependencias.md` e passa a ser usado também pela `Infrastructure`

**Armazenamento**: PostgreSQL. Uma migration (`ProcessamentoAssincrono`) cria `daily_summaries` e `summarized_documents` e dois índices em `outbox_messages`

**Mensageria**: RabbitMQ 4 com filas quorum. Publicação com confirmação e `mandatory`, consumo com confirmação manual, esperas por TTL com dead-letter `at-least-once`

**Testes**: NUnit, FluentAssertions, NSubstitute, Testcontainers (PostgreSQL e RabbitMQ), NetArchTest, como nas features anteriores

**Plataforma alvo**: Linux, macOS e Windows para quem desenvolve

**Tipo de projeto**: web-service (a API) e processo em segundo plano (o Worker, com host web só para a saúde)

**Metas de desempenho**: o resumo responde dentro do limite de `docs/arquitetura.md`, medido na 005. O Worker não tem meta própria nesta feature

**Restrições**: nenhum segredo no repositório (o Worker não usa as chaves de cifra); nada de CPF, CNPJ, chave de acesso, nome, chave de cifra nem corpo de mensagem rejeitada em fila ou log; a API continua sem depender do RabbitMQ

**Escala/escopo**: 1 projeto novo, 1 endpoint novo, 2 tabelas, 1 migration, 8 filas e 2 exchanges por prefixo, 9 chaves de configuração, 1 modo de execução do Worker

## Constitution Check

Verificação da constitution.

*GATE: precisa passar antes da pesquisa da Phase 0. Reavalie depois do design da Phase 1.*

| Princípio | Como esta feature cumpre | Status |
|-----------|--------------------------|--------|
| I. Especificação primeiro | Todo FR cita a origem. Fora do escopo ficam alarme da fila de erro, painel, limpeza da inbox e ordenação garantida, que a spec não pede | Passa |
| II. Teste primeiro e rastreabilidade | Cada história tem testes antes do código, com o vermelho registrado. Todo FR terá `[Property("Requisito", "004/FR-xxx")]` | Passa |
| III. Segurança desde o desenho | Corpo da mensagem rejeitada nunca vai à fila de erro, identificador e tipo só copiados se no formato, nada de dado pessoal em fila ou log, saúde sem detalhe, configuração sem valor em mensagem, teste de varredura de filas e logs | Passa |
| IV. Camadas com inversão de dependência | Regras (contrato do evento, política de espera, soma, publicação do outbox) na Application, com portas; RabbitMQ e SQL na Infrastructure; o Worker só compõe e hospeda. Worker e Api sem referência entre si | Passa |
| V. Simplicidade | Um projeto novo que a arquitetura já prevê, nenhum pacote novo, nenhuma biblioteca de retry ou de mensageria acima do cliente do RabbitMQ. A seleção concorrente usa `FOR UPDATE SKIP LOCKED` em vez de serviço de lock | Passa |
| VI. Concorrência e integridade | Testes de dois Workers publicando, mesmo evento duas vezes, eventos simultâneos do mesmo dia, falha entre a soma e a confirmação, falha entre a cópia e a confirmação, e API e Worker migrando juntos, todos em repetições | Passa |
| VII. Evidência real | A pessoa que desenvolve roda build, testes, formato, auditoria e rastreabilidade, e o PR traz as saídas reais | Passa |

Reavaliação depois do design da Phase 1: sem mudança. O desenho de `data-model.md` e de `contracts/` não acrescentou pacote nem processo além do Worker.

## Descobertas

| Descoberta | O que docs/arquitetura.md diz | Decisão proposta | ADR proposto |
|------------|-------------------------------|------------------|--------------|
| O ADR 12 fala em "a fila de erro", mas o RabbitMQ não deixa pular mensagens ao consumir, e devolver à fila uma mensagem que não deve voltar conta no limite de entregas da fila quorum | "mensagem fora do contrato vai para a fila de erro sem o corpo"; "o reprocessamento move só os eventos válidos que esgotaram as tentativas" | A fila de erro tem duas filas: `error` (esgotaram as tentativas, com os dados originais) e `rejected` (fora do contrato, sem corpo). O reprocessamento consome só a `error` | ajuste do ADR 12 |
| A saúde (`/health/live`, `/health/ready`) está na Api, e o Worker precisa do mesmo código | "A API e o Worker expõem `/health/live` e `/health/ready`" (ADR 20) | Mover `HealthEndpoints` para `src/FiscalDocuments.Infrastructure/Health/`, onde já mora a verificação do banco, e a Api e o Worker usam o mesmo. Sem mudança de comportamento, e os testes da 001 continuam como estão | ratificação do ADR 20 (Worker) |
| Dois projetos com `Program` público no mesmo assembly de teste deixariam o tipo ambíguo | Testes de integração sobem "API e Worker reais" | O Worker monta o host em `WorkerHost.Build(args)`, e o `Program` só o chama; os testes usam `WorkerHost` | nenhum |
| O nome das esperas não pode mudar de tempo sem colidir com a fila já declarada (o broker recusa a redeclaração com argumentos diferentes) | "As esperas são configuráveis" (ADR 12) | O tempo em milissegundos faz parte do nome da fila de espera, então mudar a configuração cria filas novas e as antigas se esvaziam sozinhas pelo dead-letter | detalhe do plano |
| O outbox da 002 não tem índice para os pendentes nem para a limpeza | "o plano da 004 define o mecanismo de seleção, o lote, o intervalo e a retenção" (ADR 9) | Dois índices parciais em `outbox_messages`, na migration da 004 | nenhum |
| O ADR 11 e a arquitetura dizem "resumo de um dia" sem dar o nome do parâmetro | "`GET /api/summaries`: `documents:read`, 200" | `date=AAAA-MM-DD`, obrigatório, 400 sem ela | ratificação do ADR 11 |

## Project Structure

Estrutura do projeto.

### Documentação (desta feature)

```text
specs/004-processamento-assincrono/
├── plan.md              # Este arquivo (saída do /speckit-plan)
├── research.md          # Saída da Phase 0 (/speckit-plan)
├── data-model.md        # Saída da Phase 1 (/speckit-plan)
├── quickstart.md        # Saída da Phase 1 (/speckit-plan)
├── contracts/           # Saída da Phase 1 (/speckit-plan)
│   ├── http.md
│   ├── mensageria.md
│   └── configuracao.md
├── checklists/
│   └── requirements.md
├── verificacoes.txt     # Verificações declaradas, se algum FR não couber num teste
└── tasks.md             # Saída da Phase 2 (/speckit-tasks; NÃO é criado pelo /speckit-plan)
```

### Código-fonte (raiz do repositório)

Projetos de `docs/arquitetura.md`, seção "Camadas". Só os arquivos novos ou alterados.

```text
src/
├── FiscalDocuments.Domain/
│   └── Documents/                      # sem arquivo novo: o resumo é só leitura e soma, sem regra de domínio própria
├── FiscalDocuments.Application/
│   ├── Events/                         # contrato do DocumentReceived (validação), motivos de rejeição, política de espera
│   ├── Outbox/PublishPending/          # caso de uso: publicar o lote do outbox
│   ├── Outbox/CleanSent/               # caso de uso: apagar os enviados antigos
│   ├── Summaries/AddToSummary/         # comando: somar o documento uma vez só
│   ├── Summaries/GetSummary/           # consulta do resumo de um dia
│   └── Documents/Ports/                # + IOutboxStore, IEventPublisher, ISummaryStore, IDaySummaryQueries
├── FiscalDocuments.Infrastructure/
│   ├── Messaging/                      # conexão resiliente, topologia, publicador, consumidor, reprocessamento, saúde do broker, opções e validadores do Worker
│   ├── Health/                         # + HealthEndpoints (movido da Api)
│   └── Persistence/                    # OutboxStore, SummaryStore, DaySummaryQueries, migration ProcessamentoAssincrono
├── FiscalDocuments.Api/
│   ├── Summaries/                      # SummaryEndpoints: GET /api/summaries
│   └── Program.cs                      # sem o RabbitMQ; usa a saúde da Infrastructure
└── FiscalDocuments.Worker/             # NOVO: Program, WorkerHost, serviços em segundo plano, configuração, saúde

tests/
├── FiscalDocuments.UnitTests/          # contrato do evento, política de espera, casos de uso com portas falsas
├── FiscalDocuments.IntegrationTests/   # Messaging/: Worker real com PostgreSQL e RabbitMQ; Api/Summaries
└── FiscalDocuments.ArchitectureTests/  # regras do Worker (referencia só Application e Infrastructure; Api e Worker sem referência entre si)
```

**Decisão de estrutura**: segue `docs/arquitetura.md`. O único projeto novo é o Worker, que a arquitetura já prevê. Cada caso de uso tem a sua pasta, como nas features anteriores.

## Complexity Tracking

Registro de complexidade.

> Preencha SOMENTE se a Constitution Check tiver exceções que precisam de justificativa

Nenhuma exceção. O Worker é o único processo acrescentado e a arquitetura já o prevê.
