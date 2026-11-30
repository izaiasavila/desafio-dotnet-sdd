---

description: "Template da lista de tarefas para implementar uma feature"
---

# Tarefas: [NOME DA FEATURE]

**Entrada**: documentos de design em `/specs/[###-feature-name]/`

**Pré-requisitos**: plan.md (obrigatório), spec.md (obrigatório, traz as user stories), research.md, data-model.md, contracts/

**Testes**: obrigatórios. Toda user story tem tarefas de teste, e elas vêm antes do código: escrever o teste, rodar e ver falhar, só então implementar. Cada tarefa de teste cita os FR e SC que cobre. Cada teste declara o requisito com o atributo NUnit `[Property("Requisito", "NNN/FR-012")]`, com o número da feature, um por requisito coberto. FR medido por carga leva o comentário `Requisito: NNN/FR-012` no script k6 (constitution, princípio II).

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
- **[Story]**: a user story a que a tarefa pertence (ex.: US1, US2, US3)
- Inclua o caminho exato dos arquivos na descrição
- Tarefas de teste citam os requisitos cobertos (ex.: "cobre FR-001, SC-002")

## Convenções de caminho

Os projetos, as pastas e o papel de cada um estão em `docs/arquitetura.md`, seção "Camadas", e
o plan.md da feature diz quais deles ela toca. Use os caminhos reais de lá. Nos exemplos
abaixo, `[Solução]` e `[Projeto]` são marcadores, não nomes.

<!--
  ============================================================================
  IMPORTANTE: as tarefas abaixo são EXEMPLOS, só para ilustrar.

  O comando /speckit-tasks DEVE substituí-las por tarefas reais, com base em:
  - as user stories de spec.md (com as prioridades P1, P2, P3...)
  - os requisitos da feature em plan.md
  - as entidades de data-model.md
  - os endpoints de contracts/

  As tarefas DEVEM ser organizadas por user story, para que cada história possa ser:
  - implementada de forma independente
  - testada de forma independente
  - entregue como um incremento de MVP

  Testes não são opcionais neste projeto: toda user story tem a subseção de testes.
  A última fase (Validation) é fixa e fica em toda feature.

  NÃO mantenha estas tarefas de exemplo no tasks.md gerado.
  ============================================================================
-->

## Phase 1: Setup (infraestrutura compartilhada)

**Objetivo**: inicialização do projeto e estrutura básica

- [ ] T001 Criar a estrutura de projetos conforme o plano de implementação
- [ ] T002 Adicionar os pacotes [pacote] em Directory.Packages.props com versão fixada
- [ ] T003 [P] Configurar análise e formatação em .editorconfig e Directory.Build.props

---

## Phase 2: Foundational (pré-requisitos que bloqueiam)

**Objetivo**: infraestrutura central que PRECISA estar pronta antes de QUALQUER user story

**CRÍTICO**: nenhuma user story começa antes do fim desta fase

Exemplos de tarefas fundamentais (ajuste ao projeto):

- [ ] T004 Configurar o DbContext e as migrations em src/[Solução].Infrastructure/Persistence/
- [ ] T005 [P] Configurar autenticação e autorização em src/[Solução].Api/Security/
- [ ] T006 [P] Configurar o mapeamento de rotas e middlewares em src/[Solução].Api/Program.cs
- [ ] T007 Criar as entidades base de que todas as histórias dependem em src/[Solução].Domain/
- [ ] T008 Configurar tratamento de erros e logging em src/[Solução].Api/
- [ ] T009 [P] Escrever as regras de camadas em tests/[Solução].ArchitectureTests/LayerTests.cs

**Checkpoint**: base pronta; a implementação das user stories pode começar

---

## Phase 3: User Story 1 - [Título] (Priority: P1) MVP

**Meta**: [Descrição curta do que esta história entrega]

**Teste independente**: [Como verificar que esta história funciona sozinha]

### Testes da User Story 1 (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.
> Cada teste leva `[Property("Requisito", "NNN/FR-###")]` para cada requisito que cobre.

- [ ] T010 [P] [US1] Teste de contrato de [endpoint] em tests/[Solução].IntegrationTests/[Feature]/[Nome]ContractTests.cs; cobre FR-001, FR-002
- [ ] T011 [P] [US1] Teste de integração de [jornada] em tests/[Solução].IntegrationTests/[Feature]/[Nome]Tests.cs; cobre FR-003, SC-001
- [ ] T012 [P] [US1] Teste de unidade de [regra] em tests/[Solução].UnitTests/[Area]/[Nome]Tests.cs; cobre FR-004

### Implementação da User Story 1

- [ ] T013 [P] [US1] Criar a entidade [Entidade1] em src/[Solução].Domain/[Area]/[Entidade1].cs conforme data-model.md `[Entidade1].[campo]`
- [ ] T014 [P] [US1] Criar a entidade [Entidade2] em src/[Solução].Domain/[Area]/[Entidade2].cs
- [ ] T015 [US1] Implementar o handler [Comando] em src/[Solução].Application/[Area]/[Comando]Handler.cs (depende de T013, T014)
- [ ] T016 [US1] Implementar o endpoint [rota] em src/[Solução].Api/Endpoints/[Area]Endpoints.cs
- [ ] T017 [US1] Acrescentar validação e tratamento de erro
- [ ] T018 [US1] Rodar os testes T010 a T012 e confirmar que passam sem alterar nenhum deles

**Checkpoint**: a User Story 1 funciona e é testável de forma independente

---

## Phase 4: User Story 2 - [Título] (Priority: P2)

**Meta**: [Descrição curta do que esta história entrega]

**Teste independente**: [Como verificar que esta história funciona sozinha]

### Testes da User Story 2 (obrigatórios, antes do código)

- [ ] T019 [P] [US2] Teste de contrato de [endpoint] em tests/[Solução].IntegrationTests/[Feature]/[Nome]ContractTests.cs; cobre FR-005
- [ ] T020 [P] [US2] Teste de integração de [jornada] em tests/[Solução].IntegrationTests/[Feature]/[Nome]Tests.cs; cobre FR-006, SC-002

### Implementação da User Story 2

- [ ] T021 [P] [US2] Criar a entidade [Entidade] em src/[Solução].Domain/[Area]/[Entidade].cs
- [ ] T022 [US2] Implementar o handler [Consulta] em src/[Solução].Application/[Area]/[Consulta]Handler.cs
- [ ] T023 [US2] Implementar o endpoint [rota] em src/[Solução].Api/Endpoints/[Area]Endpoints.cs
- [ ] T024 [US2] Integrar com os componentes da User Story 1 (se precisar)

**Checkpoint**: as User Stories 1 e 2 funcionam, cada uma de forma independente

---

## Phase 5: User Story 3 - [Título] (Priority: P3)

**Meta**: [Descrição curta do que esta história entrega]

**Teste independente**: [Como verificar que esta história funciona sozinha]

### Testes da User Story 3 (obrigatórios, antes do código)

- [ ] T025 [P] [US3] Teste de integração do consumidor [evento] em tests/[Solução].IntegrationTests/[Feature]/[Nome]ConsumerTests.cs; cobre FR-007
- [ ] T026 [P] [US3] Teste de unidade de [regra] em tests/[Solução].UnitTests/[Area]/[Nome]Tests.cs; cobre FR-008

### Implementação da User Story 3

- [ ] T027 [P] [US3] Criar [componente] em src/[Solução].Infrastructure/[Area]/[Nome].cs
- [ ] T028 [US3] Implementar o consumidor em src/[Solução].Worker/[Nome]Consumer.cs

**Checkpoint**: todas as user stories funcionam de forma independente

---

[Acrescente mais fases de user story se precisar, no mesmo padrão]

---

## Phase N: Polish & Cross-Cutting Concerns (acabamento e itens transversais)

**Objetivo**: melhorias que afetam mais de uma user story

- [ ] TXXX [P] Atualizar a documentação em docs/ e no README.md
- [ ] TXXX Limpeza e refatoração do código
- [ ] TXXX Otimização de desempenho entre as histórias
- [ ] TXXX Reforço de segurança
- [ ] TXXX Executar a validação do quickstart.md

---

## Phase N+1: Validation (validação final, fixa)

**Objetivo**: provar com a saída real dos comandos que a feature está pronta para o PR. Esta fase existe em toda feature e é a última. Se o /speckit-converge acrescentar uma fase de Convergence, rode estas tarefas de novo depois dela.

- [ ] TXXX Rodar `dotnet build` e confirmar zero avisos e zero erros
- [ ] TXXX Rodar `dotnet test` e confirmar que todos os testes passam
- [ ] TXXX Rodar o script de rastreabilidade e confirmar que todo FR da spec tem evidência (constitution, princípio II)
- [ ] TXXX Rodar `dotnet format --verify-no-changes` e confirmar que não há mudança
- [ ] TXXX Rodar `dotnet list package --vulnerable --include-transitive` e confirmar que não há pacote vulnerável
- [ ] TXXX Colar na descrição do PR as saídas reais dos comandos acima, marcar o PR como pronto para revisão e avisar a pessoa, que faz o merge

---

## Dependências e ordem de execução

### Dependências entre fases

- **Setup (Phase 1)**: sem dependências; pode começar já
- **Foundational (Phase 2)**: depende do Setup; BLOQUEIA todas as user stories
- **User Stories (Phase 3+)**: todas dependem da fase Foundational
  - podem seguir em paralelo (se houver gente)
  - ou em sequência, por prioridade (P1 → P2 → P3)
- **Polish**: depende de todas as user stories desejadas
- **Validation (última fase)**: depende de todas as anteriores, inclusive Convergence

### Dependências entre user stories

- **User Story 1 (P1)**: começa depois da Foundational (Phase 2); não depende de outras histórias
- **User Story 2 (P2)**: começa depois da Foundational (Phase 2); pode integrar com a US1, mas é testável de forma independente
- **User Story 3 (P3)**: começa depois da Foundational (Phase 2); pode integrar com US1/US2, mas é testável de forma independente

### Dentro de cada user story

- Os testes são escritos primeiro e DEVEM falhar antes da implementação
- Entidades antes de handlers
- Handlers antes de endpoints e consumidores
- Implementação central antes da integração
- A história termina com os testes dela passando, sem nenhum teste alterado para passar
- História concluída antes de passar para a próxima prioridade

### Oportunidades de paralelismo

- Todas as tarefas de Setup marcadas com [P] podem rodar em paralelo
- Todas as tarefas Foundational marcadas com [P] podem rodar em paralelo (dentro da Phase 2)
- Terminada a fase Foundational, todas as user stories podem começar em paralelo (se a equipe permitir)
- Todos os testes de uma user story marcados com [P] podem rodar em paralelo
- Entidades de uma história marcadas com [P] podem rodar em paralelo
- User stories diferentes podem ser feitas em paralelo por pessoas diferentes

---

## Exemplo de paralelismo: User Story 1

```bash
# Escrever juntos todos os testes da User Story 1:
Task: "Teste de contrato de [endpoint] em tests/[Solução].IntegrationTests/[Feature]/[Nome]ContractTests.cs; cobre FR-001, FR-002"
Task: "Teste de integração de [jornada] em tests/[Solução].IntegrationTests/[Feature]/[Nome]Tests.cs; cobre FR-003, SC-001"

# Criar juntas todas as entidades da User Story 1:
Task: "Criar a entidade [Entidade1] em src/[Solução].Domain/[Area]/[Entidade1].cs"
Task: "Criar a entidade [Entidade2] em src/[Solução].Domain/[Area]/[Entidade2].cs"
```

---

## Estratégia de implementação

### MVP primeiro (só a User Story 1)

1. Concluir a Phase 1: Setup
2. Concluir a Phase 2: Foundational (CRÍTICA; bloqueia todas as histórias)
3. Concluir a Phase 3: User Story 1
4. PARAR e VALIDAR: testar a User Story 1 de forma independente
5. Demonstrar, se estiver pronta

### Entrega incremental

1. Concluir Setup + Foundational → base pronta
2. Acrescentar a User Story 1 → testar de forma independente → demonstrar (MVP)
3. Acrescentar a User Story 2 → testar de forma independente → demonstrar
4. Acrescentar a User Story 3 → testar de forma independente → demonstrar
5. Cada história agrega valor sem quebrar as anteriores

### Estratégia com equipe em paralelo

Com várias pessoas:

1. A equipe conclui Setup + Foundational junta
2. Terminada a Foundational:
   - Pessoa A: User Story 1
   - Pessoa B: User Story 2
   - Pessoa C: User Story 3
3. As histórias terminam e se integram de forma independente

---

## Notas

- Tarefas [P] = arquivos diferentes, sem dependências
- O rótulo [Story] liga a tarefa à user story, para rastreabilidade
- Cada user story pode ser concluída e testada de forma independente
- Confirme que os testes falham antes de implementar
- Não altere um teste existente para fazer a implementação passar; se o teste está errado, mude a spec primeiro
- Faça commit após cada tarefa ou grupo lógico
- Pare em qualquer checkpoint para validar a história de forma independente
- Evite: tarefas vagas, conflito no mesmo arquivo, dependências entre histórias que quebrem a independência
