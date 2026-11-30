# Plano de implementação: Entrega

**Branch**: `006-entrega` | **Data**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Entrada**: especificação da feature em `/specs/006-entrega/spec.md`

**Nota**: este plano foi preenchido pelo comando `/speckit-plan`.

## Resumo

A feature fecha a entrega. Um script de métricas, `tools/metricas.cs`, lê as transcrições locais do Claude Code (só campos de estrutura: branch, tipo, horário e contagem de tokens), soma por feature os tokens, o tempo do agente e a espera humana, e escreve `docs/estudo-de-caso/metricas-medicao.md` com os números e as definições do cálculo; com `--atualizar` completa as três colunas de `metricas.md`, e com `--commits` conta os commits de cada feature pelo git. Três testes de documentação conferem os links do README e do estudo de caso, a ausência de caminho de máquina e e-mail pessoal nos arquivos versionados e que os números da leitura existem nas fontes. O README é conferido num clone novo, com Docker e sem Docker, e a leitura do estudo de caso (`docs/estudo-de-caso/leitura.md`) interpreta as métricas com número e fonte. O ROADMAP e o README mostram as seis etapas como feitas, e a lista de melhorias do README passa a ser a de "Fora do escopo" do ROADMAP com o ADR de cada item.

## Referências lidas

- `docs/desafio.md`: E1 a E5.
- `.specify/memory/constitution.md`: versão 1.1.0, em especial os princípios I (o PR lista os FR), II (evidência) e VII.
- `docs/arquitetura.md`: Visão geral, Testes, estrutura de pastas.
- `ROADMAP.md`: feature 006-entrega e a lista "Fora do escopo".
- `docs/adr/`: ADR 4, 7, 8, 9, 12, 13, 17, 19 e 21.
- `specs/001-fundacao` a `specs/005-qualidade-e-performance` e `docs/estudo-de-caso/`.

## Technical Context

Contexto técnico.

**Linguagem/versão**: C# no .NET 10, SDK fixado em `global.json`; o script de métricas é um arquivo único, como `tools/rastreabilidade.cs`

**Dependências principais**: nenhuma nova. `System.Text.Json` para as transcrições, `git` pela linha de comando para os commits

**Armazenamento**: nenhum. As entradas são arquivos `.jsonl` fora do repositório; as saídas são dois arquivos Markdown

**Testes**: NUnit e FluentAssertions, como nas features anteriores. Os testes do script rodam o próprio script contra transcrições de exemplo montadas em pasta temporária

**Plataforma alvo**: macOS, Linux e Windows para o script; o caminho da pasta padrão das transcrições é o do Claude Code do sistema

**Tipo de projeto**: ferramenta de linha de comando de uso interno e documentação; não toca a API nem o Worker

**Metas de desempenho**: o script lê 25 MB de transcrições em até 30 segundos

**Restrições**: o script nunca grava nem mostra texto de mensagem, entrada de ferramenta, caminho de máquina, nome de usuário nem identificador de sessão; recusa uma pasta de entrada dentro do repositório; as transcrições nunca entram no repositório

**Escala/escopo**: 1 script, 2 arquivos de saída, 4 testes novos de documentação e de script, 1 documento de leitura, README e ROADMAP

## Constitution Check

Verificação da constitution.

*GATE: precisa passar antes da pesquisa da Phase 0. Reavalie depois do design da Phase 1.*

| Princípio | Como esta feature cumpre | Status |
|-----------|--------------------------|--------|
| I. Especificação primeiro | Todo FR cita a origem (E1 a E5, o ROADMAP). Fora do escopo ficam reescrita de histórico, publicar transcrições, custo em dinheiro, comparação com outro projeto e CI | Passa |
| II. Teste primeiro e rastreabilidade | O script, os links, a varredura do repositório e os números da leitura têm teste NUnit com `[Property("Requisito", "006/FR-###")]`, escrito antes. O que não cabe num teste (README seguido num clone novo, seções, status) vai em `verificacoes.txt` | Passa |
| III. Segurança desde o desenho | O script lê só campos de estrutura e um teste com texto, caminho e nome postos de propósito prova que nada vaza; a pasta de entrada dentro do repositório é recusada; a varredura do repositório confere segredo, caminho e e-mail | Passa |
| IV. Camadas com inversão de dependência | A feature não toca `src/`. O script é uma ferramenta isolada em `tools/` | Passa |
| V. Simplicidade | Um arquivo de script, nenhum pacote novo, nenhum formato novo de arquivo de resultado além de Markdown | Passa |
| VI. Concorrência e integridade | Não se aplica a esta feature (não há estado compartilhado). O script é determinístico: a mesma entrada dá o mesmo resultado | Passa |
| VII. Evidência real | A medição e as saídas do script, a conferência do README num clone novo e a validação final entram em `evidencias/` como saíram | Passa |

Reavaliação depois do design da Phase 1: sem mudança.

## Descobertas

| Descoberta | O que a spec ou a arquitetura diz | Decisão proposta | ADR proposto |
|------------|----------------------------------|------------------|--------------|
| A mesma resposta do agente aparece em mais de uma linha da transcrição (um bloco por conteúdo), cada uma com o mesmo `usage` | FR-012: contar uma vez | Contar por identificador da mensagem, e tomar o maior valor de cada campo de `usage` quando as linhas divergem (research R2) | nenhum |
| Os agentes auxiliares têm arquivos próprios em `<sessão>/subagents/` | FR-013 e a decisão do clarify | Ler esses arquivos como tokens do auxiliar, sem tempo (research R3) | nenhum |
| `tools/rastreabilidade.cs` varre `tests/**/*.cs` e tudo que parece `Property("Requisito", ...)`: os testes novos não podem trazer exemplos desse texto montados como literais | constitution, princípio II | Os testes montam o texto de exemplo em tempo de execução, como `TraceabilityScriptTests` | nenhum |
| O ADR 4 e o ADR 21 já justificam banco e licenças; a seção de melhorias do README hoje lista itens que o ROADMAP não tem como "Fora do escopo" | FR-007 | A seção passa a listar os itens do ROADMAP com o ADR, mais os de continuidade que a 005 deixou (research R9) | nenhum |

## Project Structure

Estrutura do projeto.

### Documentação (desta feature)

```text
specs/006-entrega/
├── plan.md              # este arquivo
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── metricas.md      # o script de métricas: entradas, saídas, definições, códigos de saída
│   └── documentacao.md  # o que os testes de documentação conferem
├── checklists/
├── verificacoes.txt
├── evidencias/
└── tasks.md             # Phase 2 (/speckit-tasks)
```

### Código-fonte (raiz do repositório)

```text
tools/
├── rastreabilidade.cs                # já existe
└── metricas.cs                       # novo: tokens, tempo do agente, espera humana e commits

docs/
├── estudo-de-caso/
│   ├── metricas.md                   # as três colunas e os commits completados pelo script
│   ├── metricas-medicao.md           # gerado: números por feature e definições do cálculo
│   └── leitura.md                    # novo: o que o agente entregou, o retrabalho e a intervenção humana
README.md, ROADMAP.md

tests/
├── FiscalDocuments.UnitTests/Tools/MetricsScriptTests.cs                 # o script contra transcrições de exemplo
└── FiscalDocuments.ArchitectureTests/
    ├── DocumentationLinksTests.cs     # links relativos do README e de docs/estudo-de-caso
    ├── PublicRepositoryTests.cs       # segredo, caminho de máquina e e-mail pessoal nos arquivos versionados
    ├── RoadmapAlignmentTests.cs       # melhorias do README iguais ao "Fora do escopo" do ROADMAP e status das seis etapas
    └── CaseStudyNumbersTests.cs       # números da leitura existem nas fontes
```

**Decisão de estrutura**: nenhum projeto novo. O script fica em `tools/`, ao lado do de rastreabilidade, e os testes de documentação ficam com os de arquitetura, que já leem arquivos do repositório.

## Complexity Tracking

Registro de complexidade.

> Preencha SOMENTE se a Constitution Check tiver exceções que precisam de justificativa

Nenhuma exceção.
