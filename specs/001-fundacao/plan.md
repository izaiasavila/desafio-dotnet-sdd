# Plano de implementação: Fundação

**Branch**: `001-fundacao` | **Data**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Entrada**: especificação da feature em `/specs/001-fundacao/spec.md`

**Nota**: este plano foi preenchido pelo comando `/speckit-plan`.

## Resumo

A solução nasce em camadas e sobe uma API sem regra de negócio, mas com tudo o que as features seguintes precisam: autenticação por escopo com política padrão que nega, formato único de erro, saúde, OpenAPI em desenvolvimento, configuração validada na subida, migrations seguras, três suítes de teste e as verificações de rastreabilidade, versões e licenças. A pesquisa ([research.md](research.md)) fixou os pacotes e as licenças pelo nuspec, o desenho dos escopos, do mapeamento de erros e das migrations, e a infraestrutura de testes. O que nenhuma feature seguinte deve redecidir: o ponto de extensão de endpoints, o mapeamento de erros e o script de rastreabilidade.

## Referências lidas

- `docs/desafio.md`: R5, R9, O2, E1.
- `.specify/memory/constitution.md`: versão 1.0.0.
- `docs/arquitetura.md`: Visão geral, Stack, Camadas, Contrato público, Segurança, Erros, Concorrência e integridade, Testes.
- `ROADMAP.md`: feature 001-fundacao. Ratifica os ADRs 5, 18 e 20 (parte da API).
- `docs/adr/`: ADR 3, 4, 5, 13, 16, 18, 20 e 21.

## Technical Context

Contexto técnico.

Fonte: `docs/arquitetura.md`, seção "Stack", e [research.md](research.md) para as versões.

**Linguagem/versão**: C# no .NET 10, SDK fixado em `global.json`

**Dependências principais**: ASP.NET Core Minimal APIs, MediatR 12.5.0, EF Core 10.0.15 com Npgsql 10.0.4, Scalar 3.3.0 (lista completa em `research.md`, R1)

**Armazenamento**: PostgreSQL 17, sem tabelas de negócio. Só a tabela de histórico de migrations

**Mensageria**: RabbitMQ 4 no ambiente local e nos testes. A API não o usa

**Testes**: NUnit 4.6.1, FluentAssertions 7.2.2, NSubstitute 6.2.0, Testcontainers 4.17.0, NetArchTest 1.3.2

**Plataforma alvo**: Linux, macOS e Windows para quem desenvolve

**Tipo de projeto**: web-service (só a API nesta feature)

**Metas de desempenho**: prontidão 503 em até 5 s com o banco fora; configuração inválida derruba a API em até 10 s; suíte inteira em até 5 min; clone até a suíte rodando em até 15 min

**Restrições**: nenhum segredo no repositório; nada de token, senha ou chave em log ou mensagem de erro; só as credenciais padrão dos contêineres locais podem ficar no repositório (`docs/arquitetura.md`, seção Segurança)

**Escala/escopo**: 4 projetos de produção, 3 de teste, 1 script de rastreabilidade, 1 migration vazia. Sem endpoint de negócio

## Constitution Check

Verificação da constitution.

*GATE: precisa passar antes da pesquisa da Phase 0. Reavalie depois do design da Phase 1.*

| Princípio | Como esta feature cumpre | Status |
|-----------|--------------------------|--------|
| I. Especificação primeiro | Todo FR cita a origem. Nada fora da spec: o broker só aparece no ambiente de teste, como a spec pede. A emenda da constitution (Descobertas, linha 1) nasce da spec | Passa |
| II. Teste primeiro e rastreabilidade | Cada user story tem testes antes do código. O script de rastreabilidade nasce aqui, e o FR-015 e o FR-023 usam o comando de verificação | Passa |
| III. Segurança desde o desenho | Política padrão que nega, teste que percorre os endpoints de `/api`, nada de segredo em log nem em mensagem de erro, sem dado pessoal nesta feature | Passa |
| IV. Camadas com inversão de dependência | Testes de arquitetura nascem aqui, com controle negativo. Domain e Application sem dependências proibidas | Passa |
| V. Simplicidade | Sem pacote de health check, sem cobertura, sem projeto de ferramenta. Duas exceções em Complexity Tracking | Passa com exceções |
| VI. Concorrência e integridade | Teste de duas instâncias subindo juntas, 20 vezes, sobre o mesmo banco | Passa |
| VII. Evidência real | Quem desenvolve roda build, testes, format, auditoria e rastreabilidade, e o PR traz as saídas reais. Não há CI em GitHub Actions | Passa |

Reavaliação depois do design da Phase 1: sem mudança. O desenho de `data-model.md` e de `contracts/` não acrescentou projeto, pacote nem processo.

## Descobertas

| Descoberta | O que docs/arquitetura.md diz | Decisão proposta | ADR proposto |
|------------|-------------------------------|------------------|--------------|
| O comando de verificação como terceira evidência de FR (clarify, pergunta 2) | A constitution, princípio II, lista só teste NUnit e marcador no k6 | Emenda MINOR 1.1.0 da constitution e da seção de rastreabilidade, no PR desta feature | nenhum: é emenda da constitution |
| A pasta `tools/` não aparece na estrutura | A seção Camadas lista `src/`, `tests/` e a solução | Acrescentar `tools/rastreabilidade.cs`, `docs/dependencias.md` e `docker-compose.yml` à estrutura | nenhum: a estrutura é descrição, não decisão |
| Endpoints entram por um grupo registrado na injeção de dependência (R8) | Diz só "endpoints por recurso" | Acrescentar a convenção à seção Camadas, porque as features 002 a 004 a seguem | nenhum: detalhe de organização da Api |
| O ADR 5 não tem o tipo "limite excedido" e prevê um log por caso de uso que nenhum FR pede | A tabela do ADR 5 termina em 428 | Acrescentar `429 limite excedido` à tabela e tirar o behavior de log do ADR 5: ele entra na feature que tiver um FR de log | ajuste do ADR 5 (ratificação) |
| O ADR 18 diz "sempre segredos fora do repositório" sem a exceção dos contêineres locais | A seção Segurança já abre a exceção | Citar a exceção no ADR 18 ao ratificá-lo | ajuste do ADR 18 (ratificação) |
| O CI em GitHub Actions saiu do escopo: a conta não tem Actions, e o enunciado não pede CI | A constitution (VII) e o ADR 21 citam o CI e o ruleset que o exige | Tirar o CI e o check exigido da constitution, do ADR 21 e do ROADMAP, e manter as verificações como comandos locais com as saídas no PR | ajuste do ADR 21; emenda 1.1.0 da constitution |
| O ADR 21 aceita o teste de licenças só por lista, mas pacotes com `OR` e sem licença no nuspec existem | Aceita MIT, Apache-2.0, BSD, PostgreSQL | O teste aceita `OR` com uma alternativa aprovada e aceita a declaração em `docs/dependencias.md` quando o nuspec não traz expressão | ajuste do ADR 21 |

## Project Structure

Estrutura do projeto.

### Documentação (desta feature)

```text
specs/001-fundacao/
├── plan.md              # Este arquivo (saída do /speckit-plan)
├── research.md          # Saída da Phase 0 (/speckit-plan)
├── data-model.md        # Saída da Phase 1 (/speckit-plan)
├── quickstart.md        # Saída da Phase 1 (/speckit-plan)
├── contracts/           # Saída da Phase 1 (/speckit-plan)
│   ├── http.md
│   ├── configuracao.md
│   └── rastreabilidade.md
├── checklists/
│   └── requirements.md
├── verificacoes.txt     # Comandos de verificação dos FR sem teste (criado na implementação)
└── tasks.md             # Saída da Phase 2 (/speckit-tasks; NÃO é criado pelo /speckit-plan)
```

### Código-fonte (raiz do repositório)

Projetos de `docs/arquitetura.md`, seção "Camadas". O Worker e `tests/load` não nascem aqui.

```text
FiscalDocuments.slnx
global.json
Directory.Build.props
Directory.Packages.props
.editorconfig
dotnet-tools.json            # ferramenta local dotnet-ef, em .config/
docker-compose.yml
tools/rastreabilidade.cs
docs/dependencias.md
README.md                    # seção "Como rodar"

src/
├── FiscalDocuments.Domain/             # vazio nesta feature
├── FiscalDocuments.Application/
│   ├── Results/                        # Result, Error, ErrorType
│   └── DependencyInjection.cs
├── FiscalDocuments.Infrastructure/
│   ├── Persistence/                    # DbContext, migration Fundacao e a fábrica de design (as ferramentas do EF geram migrations sem subir a API)
│   ├── Health/                         # verificação do banco
│   └── DependencyInjection.cs
└── FiscalDocuments.Api/
    ├── Authentication/                 # escopos, política, requisito e handler
    ├── Errors/                         # mapeamento Result → ProblemDetails, handler do 500
    ├── Endpoints/                      # interface de grupo e mapeamento
    ├── Configuration/                  # opções do banco e do token, validadores
    ├── Health/                         # rotas de vida e prontidão
    └── Program.cs

tests/
├── FiscalDocuments.UnitTests/          # Result, mapeamento, validadores, escopos, script de rastreabilidade
├── FiscalDocuments.IntegrationTests/   # fixtures, tokens, probes, auth, erros, saúde, OpenAPI, migrations, broker
└── FiscalDocuments.ArchitectureTests/  # referências e dependências proibidas, com controle negativo
```

**Decisão de estrutura**: segue `docs/arquitetura.md`. O Domain existe para o teste de arquitetura e para a 002, e fica sem código. Os ajustes à estrutura estão na linha 2 de Descobertas.

## Complexity Tracking

Registro de complexidade.

| Violação | Por que é necessária | Alternativa mais simples rejeitada porque |
|----------|----------------------|-------------------------------------------|
| Script `tools/rastreabilidade.cs` fora da estrutura de `docs/arquitetura.md` | A constitution (princípio II) exige um script que ligue FR a evidência | Um teste NUnit dentro da suíte não executa os comandos de verificação, e um script em bash não roda no Windows. O arquivo único evita um projeto novo (`research.md`, R11) |
| `RabbitMQ.Client` e um contêiner de RabbitMQ nos testes de integração, sem a API usar o broker | A spec (FR-015, FR-016) pede o ambiente local e de testes com o broker, porque as features 002 a 005 dependem dele. Um teste de fumaça prova o caminho com e sem Docker | Adiar para a 004 deixaria o caminho "sem Docker" do broker sem prova até lá, e a 004 abriria com problema de ambiente em vez de problema do produto |
