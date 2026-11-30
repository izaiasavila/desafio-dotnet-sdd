# Prompts

Prompts relevantes, na forma em que foram escritos. Erros de digitação ficam como estão. Os comandos do Spec Kit aparecem com os argumentos passados.

## 000 Constitution, arquitetura, roadmap e ADRs

### P1, 2026-11-30

Pessoa, no início da sessão aberta na pasta do repositório, depois de colar o relatório da sessão de planejamento:

> vamos conoitniunuar ? sera que consegue analisar e ver

Resultado: análise do estado do repositório e da ordem do passo 000.

### P2, 2026-11-30

> sim, pode começar o 000 e vamos fazer em parapelo se conseguir, rode voce o spect do google e faca com total automtonia

Resultado: branch `000-constitution-e-arquitetura`; dois subagentes em paralelo (conferência dos caminhos fiscais nos XSDs oficiais e templates em português); ADRs, `ROADMAP.md` e `docs/arquitetura.md` escritos pelo agente principal; constitution pelo `/speckit-constitution`.

### P3, 2026-11-30

Pessoa, enquanto o agente trabalhava, em três mensagens seguidas:

> eu acho que tem algo errado, agente esta gerando o codigo em cima do que foi feito e nao recriando, baseado nas especiacacoes, pq temos o estudos de caso, nessa parte de template, tem o nome das paseastas, vamos revisar pra agente entender melhor nao ?

> talvez agente se perder em algum momemento

> o ROADMAP tbm

Resultado: intervenção 2.

### P4, 2026-11-30

> antes de comecar qq codigo, eu analise todos os .md realmente e visse o que poderia apagar em relacao a referencia, pois a fonte de verdade é o desafio, a arquietura que agente vai definir ou definiou e os adrs e os specs, revise tudo isso

> ate o ROADMAP

> analise o CLAUDE.md tbm

Resultado: intervenção 3.

### P5, 2026-11-30

> analise isso que o codex falou:

Seguido do texto da revisão do Codex, colado. Resposta da pessoa à pergunta do agente sobre o escopo do 000: "000 enxuto (Recomendado)".

Resultado: intervenções 4 e 5.

### P6, 2026-11-30

> revise ate os commits

> tbm

Resultado: intervenção 6.

### P7, 2026-11-30

> abnalise o que o codex falou agora

Seguido do texto da segunda revisão do Codex, colado, e de:

> outra coisa tem arquivos .md que estmaos referenciado que nao existe, era bom analise isso

Resultado: intervenção 7.

### P8, 2026-11-30

> analise isso

Seguido do texto da terceira revisão do Codex, colado, e de:

> e faca hj o merge logo, tem auytorizacao

Resultado: intervenção 8.

## 001 Fundação

### P9, 2026-11-30

> pode começar a 001-fundacao com o speckit-specify, pode rodar

Argumento passado ao `/speckit-specify`: o objetivo, os três perfis de usuário, dez comportamentos esperados e as fontes permitidas, sem decisão de implementação. Durante a execução, a pessoa lembrou de usar a skill `/speckit-specify`, que já estava em execução.

Resultado: branch `001-fundacao`, `specs/001-fundacao/spec.md` e `checklists/requirements.md`.

### P10, 2026-11-30

> rode o clarify

Sem argumento. O agente fez 3 perguntas, uma por vez, e a pessoa escolheu a opção recomendada nas três.

Resultado: seção `## Clarifications` na spec e intervenção 9.

### P11, 2026-11-30

> /speckit-clarify

Segunda rodada, sem argumento. O agente releu a spec, achou uma inconsistência entre o FR-006 e o mapeamento provado, e fez 1 pergunta. A pessoa escolheu a opção recomendada.

Resultado: pergunta 4 registrada em `## Clarifications`.

### P12, 2026-11-30

> /speckit-plan

Sem argumento. O agente consultou o NuGet, o Docker Hub e as releases do GitHub para fixar versões e conferiu as licenças nos nuspecs.

Resultado: `plan.md`, `research.md`, `data-model.md`, `contracts/` e `quickstart.md` em `specs/001-fundacao/`; intervenção 10.

### P13, 2026-11-30

> /speckit-tasks

Sem argumento. Ao desenhar as tarefas, o agente corrigiu duas inconsistências do próprio plano e da spec: o behavior de log do ADR 5, que nenhum FR pede, e a premissa sobre quando ligar a regra da `main`, que não fechava com a verificação do FR-023 rodando no CI.

Resultado: `specs/001-fundacao/tasks.md`, 68 tarefas.

### P14, 2026-11-30

> deixa da formsa que crie a branch e commit e cada commando, analise pra ver, agente usou isso no energy, veja se podemos criar ver como estava congfigurado la

Resultado: o checkout do Energy usa checkpoints próprios. Neste repositório, os hooks do Spec Kit criam a branch no `specify` e registram as alterações ao fim das etapas. Intervenção 11.

### P14, 2026-11-30

> /speckit-analyze

Sem argumento. O relatório teve 10 achados (nenhum CRITICAL) e perguntou se aplicava as correções.

> sim

Resultado: `tasks.md` passou de 68 para 74 tarefas, `data-model.md` ganhou nomes de campo citáveis e `research.md` foi alinhado. Intervenção 11.

### P15, 2026-11-30

> analise os hooks do speckit

Em várias mensagens seguidas, a pessoa apontou que o Spec Kit não estava commitando nem criando branches, e pediu para analisar os hooks, o `CLAUDE.md` e os commits.

Resultado: análise dos hooks, cinco commits da 001 e intervenção 12.

### P16, 2026-11-30

> pode começar a implementação das fases 1 e 2 e use o /speckit-implement

Argumento passado ao `/speckit-implement`: só as fases 1 e 2, parar no checkpoint, conferir branch e diff antes do commit automático, mensagens em português com o trailer de IA.

Resultado: T001 a T010 concluídas, `dotnet build` com 0 avisos e 0 erros.

### P17, 2026-11-30

> vamos seguir ate o final da implemtnacano usando tudo o /speckit-implement

Argumento passado ao `/speckit-implement`: fases 3 a 9, testes antes do código com o vermelho registrado, parar na T059 (ruleset da `main`), sem merge, push só na T058.

### P18, 2026-11-30

> voce nao pode usar subagentes para desenvovler em paraolo nao ?

> pode seguir até o PR em rascunho

Resultado: a US5 foi implementada por um subagente em worktree isolado.

### P19, 2026-11-30

> e o docker ? apague os dockes antigos do outro

Resultado: intervenção 14.

### P20, 2026-11-30

> CI ?

> voce nao consegue nao agente tem cli do git aqui

> agente nao tem git actions nao

> pode tirar isso

> de onde tirou isso

> vamos apagar isso entao

Resultado: o agente confirmou que o erro do GitHub era de cobrança, localizou a origem do CI no plano aprovado e, sem tê-lo conferido contra o enunciado, o retirou da spec, do plano, das tarefas, da constitution e do ADR 21. Intervenção 15.

### P21, 2026-11-30

> tem uma pr aberta https://github.com/izaiasavila/desafio-dotnet-sdd/pull/2 analise pra agente fechar ela

Resultado: o agente terminou a validação, rodou o `/speckit-converge` (Converged), atualizou a descrição do PR #2 com as saídas reais, marcou-o como pronto e entregou a análise de merge. O merge ficou com a pessoa.

## 002 Ingestão de documentos

### P22, 2026-11-30

> comece a 002 com o speckit-specify, voce tem autorizacao de ir segindo e rodar os comandos do spec kit, precisamos fazer ate o final recise

Argumento passado ao `/speckit-specify`: o objetivo, os três perfis de usuário, 13 comportamentos esperados e as fontes permitidas, sem decisão de implementação. Os demais comandos (`clarify`, `plan`, `checklist`, `tasks`, `analyze` e `implement`) rodaram sem argumento novo, na ordem do fluxo.

Resultado: spec com 31 FR e 9 SC, 2 decisões do clarify, plano sem pacote novo, checklist de segurança com 29 itens (7 achados), 72 tarefas e 6 correções do analyze. Intervenções 17 e 18.

## 003 Gerenciamento de documentos

### P23, 2026-11-30

> faz o merge da PR 3 e manda pra main e vamos continuar pra proxima

Argumento passado ao `/speckit-specify`: o objetivo (lista com filtros e paginação, detalhe com CPF mascarado, download do XML, alteração do status e exclusão sem apagar, ambas com concorrência otimista, e 410 para excluído), os quatro escopos e as fontes permitidas, sem decisão de implementação. Os demais comandos (`clarify`, `plan`, `checklist`, `tasks`, `analyze` e `implement`) rodaram sem argumento novo, na ordem do fluxo, depois de "continue, voce tem autorizacao de seguir autonoma".

Resultado: spec com 27 FR e 8 SC, 2 decisões do clarify, plano sem pacote novo, checklist de segurança com 32 itens (5 achados), 68 tarefas e 4 correções do analyze. Intervenções 20 e 21.

## 004 Processamento assíncrono dos documentos

### P24, 2026-11-30

> faz o merge da PR 4 e vamos pra próxima

Argumento passado ao `/speckit-specify`: o objetivo (o Worker publica o outbox no RabbitMQ, o consumidor soma no resumo diário de forma idempotente, falhas tratadas com esperas, fila de erro e reprocessamento, a consulta do resumo, a saúde do Worker e a API independente do broker) e as fontes permitidas, sem decisão de implementação. Os demais comandos (`clarify`, `plan`, `checklist`, `tasks`, `analyze` e `implement`) rodaram sem argumento novo, na ordem do fluxo, depois de "vamos ate o final pra ver se funciona".

Resultado: spec com 30 FR e 10 SC, 2 decisões do clarify, plano sem pacote novo e com o Worker como único projeto novo, checklist de segurança com 35 itens (10 achados), 77 tarefas e 3 correções do analyze. Intervenções 22 e 23.

### P25, 2026-11-30

> eu pedir pro codex dar uma analsida, pra ver estsamos indo bem, como fizemos as coisas, muito no automatico, ele viu alguns problemas, consdgue analsiar e ver se podemos ja corrigir isso e docmentar, pra agente fianlziar melhor

Anexo: a revisão do Codex das features 001 a 004, com quatro achados para a 004 (limite de entregas da fila quorum, sanitização, precisão do resumo e filtro `issuerUf`) e quatro ajustes para uma spec posterior (upload pelo Scalar e 415, chave de busca, compatibilidade de filtros e configuração local). O agente avaliou cada um no código e nas specs, corrigiu a 004 antes de implementá-la e levou o resto para a 005. Intervenção 24.

### P26, 2026-11-30

> faz o merge da PR 5 e vamos pra próxima

Argumento passado ao `/speckit-specify`: o objetivo da 005 no ROADMAP (carga nos limites da arquitetura, prova de integridade com duas APIs e dois Workers, matriz requisito → teste, auditoria de vulnerabilidades e licenças e os ajustes da revisão externa) e as fontes permitidas. Intervenção 26.

### P27, 2026-11-30

> atualize nosso README tbm

> faltou isso

> analise ele todo, agente ajustou ele pq no desafio ele pediram [trecho ENTREGA do enunciado colado] e agente tem a situacao atual tbm , analise tudo veja se esta tudo correto e testavel pelo README igual o original

Resultado: README seguido de ponta a ponta em dois clones novos, antes e depois da reescrita, e reorganizado nas quatro seções da entrega, com a situação atual e os defeitos conhecidos até a 005. Intervenção 27.

### P28, 2026-11-30

> faz o merge da PR 6 e continua a 005

> e agora ?

Argumento passado ao `/speckit-clarify`: gates 1 e 2 delegados, decidir com a opção recomendada e registrar para veto. O `/speckit-plan`, o `/speckit-checklist` (escopo de segurança e confiabilidade da medição), o `/speckit-tasks`, o `/speckit-analyze` e o `/speckit-implement` rodaram sem argumento novo, na ordem do fluxo. Resultado: spec com 25 FR e 7 SC, 3 decisões do clarify, checklist de segurança com 32 itens (5 achados), 62 tarefas e 7 correções do analyze. Intervenções 28 a 30.

### P29, 2026-11-30

> faz o merge da PR 7 e vamos pra próxima

Argumento passado ao `/speckit-specify`: o objetivo da 006 no ROADMAP (README fechado nas quatro seções da entrega e verificado num clone novo com e sem Docker, script de métricas por feature a partir das transcrições locais sem publicá-las, leitura do estudo de caso, status e melhorias) e as fontes permitidas. Os demais comandos rodaram sem argumento novo, na ordem do fluxo, com os gates 1 e 2 delegados. Uma pergunta por diálogo, sobre instalar PostgreSQL e RabbitMQ nativos para verificar o caminho sem Docker, foi respondida "Instalar e desinstalar depois". Intervenções 31 a 33.

### P30, 2026-11-30

> faz o merge da PR 8 e tenta resolver esse vazamento

O agente mesclou o PR 8, mediu o vazamento (um arquivo, dois commits) e perguntou por diálogo se reescrevia o histórico; a resposta foi "Deixar como está". Intervenção 34.
