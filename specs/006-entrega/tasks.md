---

description: "Lista de tarefas da feature 006-entrega"
---

# Tarefas: Entrega

**Entrada**: documentos de design em `/specs/006-entrega/`

**Pré-requisitos**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Testes**: obrigatórios. Toda user story tem tarefas de teste, e elas vêm antes do código: escrever o teste, rodar e ver falhar, só então implementar. Cada tarefa de teste cita os FR e SC que cobre. Cada teste NUnit declara o requisito com `[Property("Requisito", "006/FR-###")]`, um atributo por requisito. O que não cabe num teste (README seguido num clone novo, seções, status) vai em `verificacoes.txt` (T031). Os testes do script montam o texto de exemplo em tempo de execução, para não virarem evidência de requisitos que não existem quando a rastreabilidade varrer o repositório.

**Teste existente**: não altere um teste que já existe para fazer a implementação passar. Se o teste está errado, a spec muda primeiro, e o PR registra a mudança. Se a varredura nova (T023) achar caminho de máquina em arquivo antigo, corrige-se o arquivo, e não o teste.

**Privacidade**: as transcrições do Claude Code são entrada do script e nunca entram no repositório. Nenhuma tarefa lê o texto delas. Os números que o script publica são os de `metricas-medicao.md`.

**Organização**: as tarefas são agrupadas por user story. A US2 (script) vem primeiro porque a US3 (leitura) depende dos números dela; a US1 (README) e a US4 (repositório público) não dependem dela.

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
- **[Story]**: a user story a que a tarefa pertence (US1 a US4)
- Tarefas de teste citam os requisitos cobertos (ex.: "cobre FR-009, SC-004")

## Convenções de caminho

Os arquivos de cada parte estão em `plan.md`, seção "Project Structure". Os testes do script ficam em `tests/FiscalDocuments.UnitTests/Tools/`, os de documentação em `tests/FiscalDocuments.ArchitectureTests/`, e a evidência em `specs/006-entrega/evidencias/`.

## Phase 1: Setup (infraestrutura compartilhada)

**Objetivo**: confirmar nas transcrições reais as duas hipóteses do plano, sem ler texto de mensagem

- [X] T001 Confirmar a hipótese R2 (a mesma resposta aparece em mais de uma linha, e vale o maior valor de cada campo de `usage`) e a R5 (tempo do agente + espera + ocioso de uma sessão soma o intervalo entre a primeira e a última mensagem humana e o fim do último turno) com um programa descartável que imprime só contagens e totais, nunca texto, e guardar a saída em `specs/006-entrega/evidencias/hipoteses.txt`; se uma hipótese falhar, ajustar `research.md` antes de seguir

---

## Phase 2: Foundational (pré-requisitos que bloqueiam)

**Objetivo**: a estrutura mínima de que as histórias dependem

- [X] T002 Criar o esqueleto de `tools/metricas.cs` com a leitura das opções de `contracts/metricas.md`, o código de saída 2 para argumento desconhecido, a recusa de pasta dentro do repositório e de pasta sem transcrição (sem ler nada nem alterar arquivo), sem ainda medir nada (cobre FR-015)

---

## Phase 3: User Story 2 - Medir, por feature, quanto o agente consumiu e quanto esperou pela pessoa (Priority: P1)

**Objetivo**: o script soma tokens, tempo do agente e espera humana por feature e completa `metricas.md`, sem expor texto, caminho ou nome

**Teste independente**: rodar o script contra transcrições de exemplo com valores conhecidos e depois contra as reais

### Testes da história (obrigatórios, antes do código)

> Escreva estes testes PRIMEIRO, rode e confirme que FALHAM antes de implementar.

- [X] T003 [P] [US2] Em `tests/FiscalDocuments.UnitTests/Tools/MetricsScriptTests.cs`, testes do script contra transcrições de exemplo montadas em pasta temporária: totais de tokens por branch (entrada, saída, cache criado, cache lido, total); a mesma resposta em três linhas conta uma vez, com o maior valor de cada campo; o resumo de compactação não soma; os tokens de `subagents/` entram na branch e na coluna dos auxiliares, e o tempo deles não entra no do agente; tempo do agente, espera de até 30 minutos, ocioso acima disso e `--ociosidade` trocando o limite; mensagem sem branch herda a anterior; `main` e `docs/...` caem em "fora de feature"; feature sem mensagem sai "sem transcrição" e nunca zero (cobre FR-009, FR-010, FR-012, FR-013, FR-016, SC-003)
- [X] T004 [P] [US2] Em `MetricsScriptTests.cs`, testes de privacidade e de recusa: um texto marcante, um caminho de máquina, um nome de usuário e um identificador de sessão postos de propósito em todos os campos que não são de estrutura não aparecem no arquivo gerado, na tela nem na mensagem de erro de uma linha ilegível; a pasta de entrada dentro do repositório é recusada com código 2 sem ler nada; a pasta sem transcrição sai com 2 e não altera arquivo; as linhas ilegíveis são contadas e informadas (cobre FR-014, FR-015, SC-004)
- [X] T005 [P] [US2] Em `MetricsScriptTests.cs`, testes de determinismo e de atualização: duas execuções dão o mesmo `metricas-medicao.md` byte a byte e sem data nem máquina; `--atualizar` completa só as colunas Tokens, Tempo do agente e Espera humana de `metricas.md` sem mexer nas outras e uma segunda execução não muda o arquivo; `--commits` completa a coluna Commits a partir de um repositório git de exemplo, contando os commits da branch sem o merge (cobre FR-011, FR-016, FR-017)
- [X] T006 [US2] Rodar T003 a T005 e confirmar que falham (o script ainda não mede), guardando a saída em `specs/006-entrega/evidencias/us2-vermelho.txt`

### Implementação da história

- [X] T007 [US2] Em `tools/metricas.cs`, ler as linhas de conversa só pelos campos de estrutura de `data-model.md` (sem deserializar texto), atribuir cada uma à branch pela regra de `research.md` R4, contar cada resposta uma vez pelo `message.id` com o maior valor por campo (R2) e somar os tokens por feature, principal e auxiliares (depende de T006; cobre FR-009, FR-012, FR-013)
- [X] T008 [US2] Em `tools/metricas.cs`, calcular mensagem humana, turno, tempo do agente, espera humana e ocioso pela definição de `research.md` R5 (limite de `--ociosidade`, 30 por padrão) e contar mensagens humanas e linhas ignoradas (cobre FR-009, FR-010, FR-014)
- [X] T009 [US2] Em `tools/metricas.cs`, escrever `docs/estudo-de-caso/metricas-medicao.md` (definições, limite de ociosidade, regra de atribuição e a tabela por feature e "fora de feature", sem data nem máquina, com "sem transcrição" onde não há mensagem) e, com `--atualizar`, completar as três colunas de `metricas.md` sem alterar as outras; com `--commits`, contar os commits de cada feature pelo git e completar a coluna Commits (cobre FR-010, FR-011, FR-016, FR-017)
- [X] T010 [US2] Rodar T003 a T005 até passarem, sem alterar nenhum teste anterior, e guardar a saída em `evidencias/us2-verde.txt`, mais três rodadas seguidas da suíte
- [X] T011 [US2] Rodar o script contra as transcrições reais da máquina (`--atualizar` e `--commits`), guardar a saída da tela em `evidencias/metricas.txt` (só números e nomes de branch) e conferir que `metricas.md` ficou sem "a medir" e sem "a contar no PR", exceto a 006, que fica como "em andamento" até o fim (cobre SC-003)
- [X] T012 [US2] Conferir que `metricas-medicao.md` e a saída guardada não trazem caminho de máquina, nome de usuário nem identificador de sessão, com `grep` sobre os dois arquivos e o resultado em `evidencias/metricas.txt` (cobre SC-004)

---

## Phase 4: User Story 1 - Rodar o projeto seguindo só o README, com ou sem Docker (Priority: P1)

**Objetivo**: o README tem as quatro seções, diz que o Docker é opcional, e cada caminho foi seguido num clone novo

**Teste independente**: clone novo, README seguido com Docker e sem Docker, com a saída guardada

### Testes da história (obrigatórios, antes do código)

- [X] T013 [P] [US1] Em `tests/FiscalDocuments.ArchitectureTests/DocumentationLinksTests.cs`, testes de links per `contracts/documentacao.md`: todo link relativo de `README.md` e de `docs/estudo-de-caso/*.md` leva a arquivo ou pasta que existe, e a âncora, a um título que existe (regra de âncora do GitHub); link `http`, `https` e `mailto` é ignorado; a falha lista arquivo e linha; um arquivo de exemplo com um link quebrado e uma âncora quebrada prova que o teste falha (cobre FR-005, SC-002)
- [X] T014 [US1] Rodar T013 e confirmar o que falha ou passa hoje, guardando em `evidencias/us1-vermelho.txt`; anotar os links quebrados que existirem

### Implementação da história

- [X] T015 [US1] Corrigir os links e âncoras quebrados que T014 achar, sem alterar o teste, e fechar o README: as quatro seções com esses nomes e nessa ordem, o aviso de que o Docker é opcional no começo e a lista de pré-requisitos (`openssl`, `curl`, `python3`, SDK, PostgreSQL, RabbitMQ) num lugar só (cobre FR-001, FR-002, FR-004, FR-005)
- [X] T016 [US1] Perguntar à pessoa, por diálogo, se pode instalar na máquina o PostgreSQL 17 e o RabbitMQ 4 (por exemplo `brew install postgresql@17 rabbitmq`) para verificar o caminho sem Docker; sem a autorização, seguir para T018 e registrar o motivo (cobre FR-003)
- [X] T017 [US1] Com a autorização de T016, seguir o caminho "sem Docker" do README num clone novo sob `/Users` (sem os `user-secrets` da máquina), com os serviços nativos: criar o banco, subir a API e o Worker, enviar, consultar, ver o resumo e rodar `dotnet test` com as variáveis `FISCAL_TESTS_*`; guardar a saída em `evidencias/readme-sem-docker.txt` e parar e desinstalar o que foi instalado se a pessoa quiser (cobre FR-003, SC-001)
- [X] T018 [US1] Seguir o caminho "com Docker" do README num clone novo sob `/Users`, com o Compose de desenvolvimento parado, até a carga reduzida, e guardar a saída em `evidencias/readme-com-docker.txt`; se T017 não pôde ser feito, escrever em `evidencias/readme-sem-docker.txt` o que foi conferido (a suíte contra instâncias fora do Compose) e o que ficou sem verificação, sem dar o caminho por conferido (cobre FR-003, SC-001)
- [X] T019 [US1] Rodar T013 até passar e a suíte inteira, e guardar o verde em `evidencias/us1-verde.txt`, mais três rodadas seguidas

---

## Phase 5: User Story 4 - Entregar o repositório público com o status e as melhorias fechados (Priority: P2)

**Objetivo**: status certo, melhorias iguais ao "Fora do escopo" do ROADMAP, repositório sem dado local

**Teste independente**: ler os status, comparar as listas e varrer os arquivos versionados

### Testes da história (obrigatórios, antes do código)

- [X] T020 [P] [US4] Em `tests/FiscalDocuments.ArchitectureTests/PublicRepositoryTests.cs`, a varredura de `git ls-files` (só texto) pelo prefixo de pasta pessoal do macOS, do Linux e do Windows e por endereço de e-mail, com `noreply@anthropic.com` e `*@users.noreply.github.com` permitidos, e a falha que diz arquivo e linha sem repetir o texto achado; um arquivo de exemplo com um caminho de máquina prova que a varredura acha (cobre FR-008, SC-006)
- [X] T021 [P] [US4] Em `tests/FiscalDocuments.ArchitectureTests/RoadmapAlignmentTests.cs`, conferir que cada item da tabela "Fora do escopo" do `ROADMAP.md` aparece na seção "Possíveis melhorias com mais tempo" do README com o ADR do ROADMAP, e que o README e o ROADMAP não têm etapa 001 a 006 fora de "feito" (esta parte fica vermelha até a T030) (cobre FR-006, FR-007, SC-007)
- [X] T022 [US4] Rodar T020 e T021 e confirmar o que falha, guardando em `evidencias/us4-vermelho.txt`; anotar os arquivos com caminho de máquina ou e-mail que a varredura achar

### Implementação da história

- [X] T023 [US4] Corrigir cada arquivo versionado que T022 achar com caminho de máquina ou e-mail pessoal (substituir por um marcador genérico ou apagar a linha), sem alterar o teste e sem reescrever o histórico (cobre FR-008)
- [X] T024 [US4] Reescrever a seção "Possíveis melhorias com mais tempo" do README per `research.md` R9: cada item de "Fora do escopo" do ROADMAP com o ADR, mais os dois de continuidade (a API criar o banco que não existe e um provedor de identidade real), e nada que as etapas já entregaram (cobre FR-007)
- [X] T025 [US4] Rodar T020 e T021 até passarem e a suíte inteira, e guardar o verde em `evidencias/us4-verde.txt`, mais três rodadas seguidas

---

## Phase 6: User Story 3 - Ler o estudo de caso: o que o agente entregou, com que retrabalho e com quanta intervenção humana (Priority: P2)

**Objetivo**: a tabela de métricas completa e a leitura com número e fonte

**Teste independente**: conferir cada número da leitura nas fontes

### Testes da história (obrigatórios, antes do código)

- [X] T026 [P] [US3] Em `tests/FiscalDocuments.ArchitectureTests/CaseStudyNumbersTests.cs`, conferir per `contracts/documentacao.md` que todo número entre crases em `docs/estudo-de-caso/leitura.md` existe em `metricas.md`, em `metricas-medicao.md` ou entre as contagens de `intervencoes.md` (linhas e linhas por tipo), que `leitura.md` traz a seção de limites do estudo, e que `metricas.md` não tem "a medir" nem "a contar no PR" (a 006 pode dizer "em andamento"); um arquivo de exemplo com um número inexistente prova que o teste falha (cobre FR-018, FR-019, SC-003, SC-005)
- [X] T027 [US3] Rodar T026 e confirmar que falha (a leitura ainda não existe), guardando em `evidencias/us3-vermelho.txt`

### Implementação da história

- [X] T028 [US3] Escrever `docs/estudo-de-caso/leitura.md`: por feature (000 a 006), o que o agente entregou (requisitos, testes, ADRs), o retrabalho (falhas pegas, tarefas do converge, erros do agente) e a intervenção humana (gates, correções de instrução, decisões, agrupadas por tipo como em `intervencoes.md`), com cada número entre crases e a fonte ao lado, mais a seção "O que este estudo não consegue dizer" (cobre FR-018, FR-019)
- [X] T029 [US3] Rodar T026 até passar e a suíte inteira, e guardar o verde em `evidencias/us3-verde.txt`, mais três rodadas seguidas

---

## Phase 7: Polish & Cross-Cutting Concerns (acabamento e itens transversais)

**Objetivo**: status, registros e verificações declaradas

- [X] T030 [P] Atualizar o `ROADMAP.md` e a tabela e o texto da seção Situação do `README.md` para as etapas 001 a 006 como feitas, sem aviso de defeito corrigido, e acrescentar o link da leitura do estudo de caso e da medição (cobre FR-006)
- [X] T031 [P] Criar `specs/006-entrega/verificacoes.txt` com as linhas dos requisitos que não cabem num teste: FR-001 (as quatro seções do README na ordem), FR-002 (o aviso de Docker opcional no começo), FR-003 (as evidências do README com e sem Docker existem), FR-004 (os pré-requisitos no README), FR-006 (as seis etapas como feitas no ROADMAP e no README), FR-010 (as definições na medição), FR-013 e FR-015 (as opções do script no contrato), FR-020 (as intervenções e os prompts até a 006)
- [X] T032 [P] Registrar a 006 no estudo de caso: as intervenções e os prompts da feature, a linha da 006 em `metricas.md` e a atualização da leitura com a 006; como o registro muda as contagens de `intervencoes.md`, rodar T026 de novo e corrigir os números da leitura que mudaram, e repetir isso na validação (cobre FR-020, SC-005)
- [X] T033 Executar a validação de `quickstart.md` e guardar as saídas e os tempos em `evidencias/quickstart.txt`

---

## Phase 8: Validation (validação final, fixa)

**Objetivo**: provar com a saída real dos comandos que a feature está pronta para o PR. Se o /speckit-converge acrescentar uma fase de Convergence, rode estas tarefas de novo depois dela.

- [X] T034 Rodar `dotnet build` e confirmar zero avisos e zero erros
- [X] T035 Rodar `dotnet test` e confirmar que todos os testes passam, três vezes seguidas na integração
- [X] T036 Regenerar `docs/matriz-requisitos.md` com `--matriz`, rodar `dotnet run tools/rastreabilidade.cs -- --executar-verificacoes` e confirmar que todo FR das specs tem evidência (constitution, princípio II)
- [X] T037 Rodar `dotnet format --verify-no-changes` e confirmar que não há mudança
- [X] T038 Rodar `dotnet list package --vulnerable --include-transitive` e confirmar que não há pacote vulnerável
- [X] T039 Guardar as saídas de T034 a T038 em `evidencias/validacao.txt`
- [X] T040 Abrir o PR da feature em rascunho, colar na descrição as saídas reais de T034 a T038, os FR atendidos, o que não pôde ser verificado (se houver) e a lista de testes existentes alterados (nenhum esperado), marcar o PR como pronto para revisão e avisar a pessoa, que faz o merge (gate 3)

---

## Dependências e ordem de execução

### Dependências entre fases

- **Setup (Phase 1)** e **Foundational (Phase 2)**: sem dependências; bloqueiam a US2
- **US2 (Phase 3)**: depende de T001 e T002
- **US1 (Phase 4)** e **US4 (Phase 5)**: dependem só do Setup; podem andar em paralelo com a US2
- **US3 (Phase 6)**: depende da US2 (os números) e da US4 (a lista de melhorias não muda a leitura, mas o `intervencoes.md` fechado vem do Polish)
- **Polish (Phase 7)**: depende de todas as user stories
- **Validation (Phase 8)**: depende de todas as anteriores, inclusive Convergence

### Dentro de cada história

- Testes e vermelho primeiro, depois o código, depois o verde
- T016 pede autorização à pessoa antes de instalar qualquer pacote; sem ela, o caminho sem Docker fica marcado como não verificado de ponta a ponta

### Oportunidades de paralelismo

- T003 a T005; T013; T020 e T021; T030 a T032 em arquivos diferentes

---

## Estratégia de implementação

1. **Script primeiro (US2)**, porque a leitura (US3) precisa dos números e porque é a parte com mais risco de privacidade.
2. **README (US1) e repositório público (US4)** em seguida; a verificação do README num clone novo é a prova de que a entrega funciona, e fica por último dentro da história para pegar o texto final.
3. **Leitura (US3)** depois de tudo, com os números reais.
4. Cada história termina com a suíte inteira verde, rodada mais de uma vez antes do commit; nunca encadear o commit depois dos testes.

## Notas

- `[P]` quer dizer arquivos diferentes e nenhuma dependência de tarefa incompleta
- O `[USn]` liga a tarefa à história, para a rastreabilidade
- Confirme que os testes falham antes de implementar
- Marque a tarefa como `[X]` ao concluí-la
- A evidência é sempre a saída real do comando

---

## Phase 9: Convergence

- [X] T041 Acrescentar a 006 a `docs/estudo-de-caso/leitura.md` (o que entregou, o retrabalho e a intervenção, com os números da medição final e a nota de que a linha da 006 vale até a última execução do script), depois de rodar `dotnet run tools/metricas.cs -- --atualizar --commits` pela última vez, e rodar `CaseStudyNumbersTests` de novo para corrigir os números que mudarem, per FR-018 (partial)
- [X] T042 Atualizar em `specs/006-entrega/plan.md` a seção Project Structure com `tests/FiscalDocuments.ArchitectureTests/RoadmapAlignmentTests.cs`, per plan: Project Structure (partial)
- [X] T043 Rodar de novo o caminho com Docker do README num clone novo e registrar em `specs/006-entrega/evidencias/readme-com-docker.txt` o tempo, em segundos, do clone até o primeiro documento enviado, para conferir os 15 minutos, per SC-001 (partial)
