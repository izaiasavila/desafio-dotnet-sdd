# Especificação da feature: Entrega

**Branch da feature**: `006-entrega`

**Criada em**: 2026-11-30

**Status**: Rascunho

**Entrada**: descrição do usuário: "Entrega (E1 a E5 do desafio). O README fecha com as quatro seções pedidas na entrega (como rodar a aplicação e os testes, decisões de arquitetura e modelagem, como tratou dados sensíveis, possíveis melhorias com mais tempo) e instruções simples para rodar localmente sem Docker obrigatório, conferidas num clone limpo com e sem Docker; o repositório público fica pronto para o link da entrega. Um script de métricas soma, por branch de feature, tokens, tempo do agente e tempo de espera humana a partir das transcrições locais do Claude Code e completa docs/estudo-de-caso/metricas.md de todas as features (001 a 006) com os números e o cálculo usados; as transcrições ficam locais como entrada do script e nunca são publicadas nem copiadas para o repositório, porque podem conter conteúdo de trabalho, e o resultado publicado não traz trecho de conversa, caminho de máquina nem nome de usuário. O estudo de caso fecha com as métricas por branch e a leitura delas (o que o agente entregou, com que retrabalho e com quanta intervenção humana). Atualizar o status da 005 para feito no ROADMAP e no README e fechar a lista de melhorias do README com o que de fato ficou fora do escopo (os itens fora do escopo do ROADMAP, com o ADR de cada um). Fontes permitidas: docs/desafio.md, constitution, ROADMAP.md (006-entrega), docs/arquitetura.md, docs/adr/, specs/001 a 005 e docs/estudo-de-caso/."

<!--
  Idioma: escreva tudo em português do Brasil.

  Os títulos de seção em inglês ficam como estão, com a tradução na linha de baixo.
  As skills do Spec Kit (specify, clarify, analyze, converge, tasks) localizam as
  seções por esses nomes. Não traduza nem renomeie esses títulos.

  A spec descreve comportamento: o que o sistema faz e por quê. Não registra decisão
  de implementação (linguagem, framework, banco, estrutura de código). Isso fica no
  plan.md e em docs/arquitetura.md.

  O /speckit-clarify cria, logo abaixo deste cabeçalho, a seção `## Clarifications`
  com subtítulos `### Session YYYY-MM-DD`. Mantenha esses dois nomes em inglês.
-->

## Clarifications

### Session 2026-11-30

Decididas pelo agente por delegação da pessoa (gates 1 e 2), com a opção recomendada. A pessoa pode vetar.

- Q: A partir de quanto tempo sem mensagem uma pausa deixa de ser espera humana? → A: 30 minutos. Uma pausa de até 30 minutos entre o fim de um turno do agente e a mensagem seguinte da pessoa conta como espera humana; acima disso, o tempo é "ocioso" e não entra em nenhum dos totais. O valor fica escrito junto do resultado e pode ser trocado por opção do script.
- Q: O tempo dos agentes auxiliares (subagentes) entra no tempo do agente? → A: Não. Os tokens deles entram no total da branch e aparecem também separados, mas o tempo do agente é só o da sessão principal, porque os auxiliares rodam em paralelo e somariam tempo que a pessoa não esperou.
- Q: Como se verifica o caminho "sem Docker" do README? → A: Com PostgreSQL 17 e RabbitMQ 4 instalados na máquina como processos nativos, e não como contêineres. Instalar pacotes na máquina de quem desenvolve só com a autorização explícita da pessoa; sem ela, o agente verifica o que dá e a evidência diz o que ficou sem verificação, sem dar o caminho por conferido.

## User Scenarios & Testing *(mandatory)*

Cenários de usuário e testes. Seção obrigatória.

### User Story 1 - Rodar o projeto seguindo só o README, com ou sem Docker (Priority: P1)

Quem recebe o link do repositório público precisa subir a API, o Worker e os testes seguindo só o README, numa máquina limpa, e o Docker é opcional. O README tem as quatro seções que o enunciado pede na entrega e cada passo foi seguido de verdade num clone novo, uma vez com o Docker e uma vez com um PostgreSQL e um RabbitMQ que não são os do Compose.

**Por que esta prioridade**: é o critério de entrega do enunciado (E1 a E5). Um README que não funciona num clone limpo reprova a entrega, por melhor que seja o código.

**Teste independente**: clonar o repositório numa pasta nova, sem os segredos da máquina de quem desenvolve, e seguir o README do início ao fim pelo caminho com Docker e pelo caminho sem Docker, anotando cada comando e o que ele respondeu.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um clone novo e o Docker, **quando** se segue o README, **então** a API, o Worker, o envio, as consultas, o resumo, a carga reduzida e a suíte de testes funcionam sem nenhum passo que o README não diga.
2. **Dado** um clone novo e um PostgreSQL e um RabbitMQ instalados na máquina como processos nativos (e não como contêineres), **quando** se segue o caminho "sem Docker" do README, **então** a API, o Worker e a suíte de testes funcionam do mesmo jeito.
3. **Dado** o README, **quando** se procuram as quatro seções do enunciado (como rodar a aplicação e os testes, decisões de arquitetura e modelagem, como tratou dados sensíveis, possíveis melhorias com mais tempo), **então** cada uma existe com esse nome, nessa ordem, e o README diz logo no começo que o Docker é opcional.
4. **Dado** uma máquina sem os segredos de quem desenvolve, **quando** o README manda gerar as chaves e o token, **então** nenhum passo depende de arquivo, variável ou pasta que só existe na máquina de quem escreveu o projeto.

---

### User Story 2 - Medir, por feature, quanto o agente consumiu e quanto esperou pela pessoa (Priority: P1)

Quem avalia o estudo de caso quer números, e não impressão: quantos tokens o agente gastou em cada feature, quanto tempo ele trabalhou e quanto tempo ficou esperando a pessoa. Um script lê as transcrições do Claude Code que ficam na máquina de quem desenvolveu, soma por branch de feature e completa a tabela do estudo de caso com os números e o cálculo. As transcrições nunca saem da máquina, e o que o script publica não traz trecho de conversa, caminho nem nome de usuário.

**Por que esta prioridade**: o repositório é um estudo de caso e a medição é o que o distingue de um projeto qualquer. Sem tokens e tempo, as três últimas colunas da tabela ficam "a medir".

**Teste independente**: rodar o script sobre transcrições de exemplo montadas pelo teste, com valores conhecidos, e conferir os totais por branch, a ausência de qualquer texto das mensagens no resultado e a recusa de uma pasta de entrada dentro do repositório; rodar sobre as transcrições reais e conferir que a tabela fica completa.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** transcrições de exemplo com mensagens em três branches, **quando** o script roda, **então** cada branch aparece com os tokens de entrada, de saída, de leitura e de criação de cache, o total, o tempo do agente e a espera humana esperados.
2. **Dado** uma mensagem de exemplo com um texto marcante e um caminho de máquina, **quando** o script roda, **então** nada disso aparece no arquivo gerado, na saída da tela nem em mensagem de erro.
3. **Dado** a pasta de transcrições dentro do repositório, **quando** o script roda, **então** ele recusa e não lê nada.
4. **Dado** uma máquina sem transcrições (um clone novo, por exemplo), **quando** o script roda, **então** ele diz que não há o que medir, sai com erro e não altera arquivo nenhum.
5. **Dado** uma mesma pasta de transcrições, **quando** o script roda duas vezes, **então** o resultado é idêntico byte a byte.
6. **Dado** uma feature sem nenhuma mensagem nas transcrições, **quando** o script roda, **então** a tabela diz "sem transcrição" e não um zero.

---

### User Story 3 - Ler o estudo de caso: o que o agente entregou, com que retrabalho e com quanta intervenção humana (Priority: P2)

Quem lê o estudo de caso chega a uma conclusão a partir de números. A tabela de métricas fica completa de 000 a 006, e uma leitura curta diz o que o agente entregou em cada feature, quanto retrabalho houve (falhas pegas na validação, tarefas do converge, correções) e quanta intervenção humana foi preciso (gates, correções de instrução, decisões), citando cada número e a fonte.

**Por que esta prioridade**: fecha a pergunta do estudo de caso. Mas só tem valor depois da medição (US2) e do README (US1).

**Teste independente**: ler a tabela e a leitura e conferir que cada número citado na leitura existe na tabela, em `intervencoes.md` ou nas evidências das features.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** a tabela de métricas, **quando** se lê, **então** as sete linhas (000 a 006) têm todos os campos preenchidos, sem "a medir" nem "a contar no PR".
2. **Dado** a leitura, **quando** se confere cada número citado, **então** ele existe na fonte indicada e bate com ela.
3. **Dado** a leitura, **quando** se procura o que ela não consegue dizer, **então** os limites do estudo estão escritos (uma máquina, um agente, uma pessoa, números que dependem da definição de tempo e de token).
4. **Dado** as intervenções registradas, **quando** a leitura as agrupa por tipo, **então** os totais batem com as linhas de `intervencoes.md`.

---

### User Story 4 - Entregar o repositório público com o status e as melhorias fechados (Priority: P2)

O repositório está pronto para o link da entrega: o status de cada etapa está certo no ROADMAP e no README, a seção de melhorias do README diz o que de fato ficou fora do escopo e por quê (cada item com o ADR), nenhum arquivo versionado traz segredo, dado pessoal ou caminho da máquina de quem desenvolveu, e todo link do README leva a um arquivo que existe.

**Por que esta prioridade**: é o acabamento da entrega, mas não deixa o projeto rodar nem mede nada.

**Teste independente**: conferir os status, abrir cada link relativo do README e da documentação, e varrer os arquivos versionados por segredo, caminho de máquina e dado pessoal.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** o ROADMAP e o README, **quando** se leem os status, **então** as etapas 001 a 006 aparecem como feitas e nenhuma como "em andamento" ou "a fazer".
2. **Dado** a seção de melhorias do README, **quando** se compara com a lista "Fora do escopo" do ROADMAP, **então** cada item do ROADMAP está lá, com o ADR que explica o motivo, e nada que já foi feito aparece como melhoria.
3. **Dado** todo link relativo do README e de `docs/estudo-de-caso/`, **quando** se segue cada um, **então** o arquivo existe e, se o link tem âncora, o título existe.
4. **Dado** os arquivos versionados, **quando** se varre o repositório, **então** não há chave, token, senha que não seja a padrão dos contêineres locais, caminho absoluto da máquina de quem desenvolveu nem endereço de e-mail pessoal.

---

### Edge Cases

Casos de borda.

- Mensagens repetidas no arquivo de transcrição (a mesma resposta gravada em mais de um bloco): contam uma vez.
- Sessão retomada depois de compactação da conversa: o resumo gerado pela compactação não é uma mensagem nova e não soma tokens duas vezes.
- Trabalho de agentes auxiliares (subagentes) e de fluxos em paralelo: os tokens deles entram no total da branch em que rodaram e aparecem separados, para quem quiser ler só o agente principal; o tempo deles não entra no tempo do agente.
- Branch que não é de feature (a `main`, uma branch de documentação como a do README): entra numa linha "fora de feature", sem inflar nenhuma feature.
- Mensagem sem branch registrada: pertence à branch da mensagem anterior da mesma sessão, e a regra está escrita junto do cálculo.
- Pausa longa entre duas mensagens (a pessoa foi dormir): conta como espera humana até 30 minutos; acima disso, o tempo é registrado como "ocioso" e não entra em nenhum dos dois totais.
- Transcrição com linha ilegível ou de formato novo: o script a ignora, conta quantas ignorou e diz isso, sem parar.
- Feature cuja branch já foi apagada ou renomeada: a branch é identificada pelas mensagens, e não pelo git.
- Número de commits: vem do git (commits da branch da feature, sem o merge), e não das transcrições.
- Máquina sem Docker e sem PostgreSQL ou RabbitMQ instalados: o README diz o que instalar, e a suíte de testes sobe os serviços em contêineres só quando o Docker existe.
- Duas sessões ao mesmo tempo: o tempo e a espera são somados por sessão, e não por relógio de parede, então somam os dois; a definição diz isso.
- A feature em andamento (a própria 006): os números dela valem até a última execução do script e os commits até o último commit antes do PR, e o PR diz isso; depois do PR, a linha não é atualizada.
- Pasta de transcrições com sessões de outros projetos: o script lê só a pasta indicada, e não procura em outras.

## Requirements *(mandatory)*

Requisitos. Seção obrigatória.

### Functional Requirements

Requisitos funcionais.

**README e execução**

- **FR-001**: O README DEVE ter, nesta ordem, as quatro seções que o enunciado pede na entrega: "Como rodar a aplicação e os testes", "Decisões de arquitetura e modelagem", "Como tratamos dados sensíveis" e "Possíveis melhorias com mais tempo" (origem: E2 a E5)
- **FR-002**: O README DEVE dizer, logo no começo, que o Docker é opcional, e DEVE trazer o caminho completo sem Docker (API, Worker e testes, com PostgreSQL e RabbitMQ instalados na máquina) e o caminho com Docker (origem: E1)
- **FR-003**: Cada caminho do README (com Docker e sem Docker) DEVE ter sido seguido, comando por comando, num clone novo, sem os segredos da máquina de quem desenvolve, com a saída guardada em `evidencias/`; o caminho sem Docker usa PostgreSQL e RabbitMQ instalados como processos nativos, e não os contêineres do Compose; sem autorização para instalá-los, a evidência diz o que não pôde ser verificado (origem: E1)
- **FR-004**: O README NÃO DEVE depender de arquivo, variável de ambiente, ferramenta ou pasta que só exista na máquina de quem escreveu o projeto, e cada pré-requisito (SDK, PostgreSQL, RabbitMQ, `openssl`, `curl`, `python3`) DEVE estar dito onde é preciso (origem: E1)
- **FR-005**: Todo link relativo do README e de `docs/estudo-de-caso/` DEVE levar a um arquivo que existe e, quando traz âncora, a um título que existe

**Status e melhorias**

- **FR-006**: O ROADMAP e a tabela de situação do README DEVEM mostrar as etapas 001 a 006 como feitas ao fim da feature, e o texto da seção Situação DEVE descrever o estado final, sem aviso de defeito corrigido
- **FR-007**: A seção "Possíveis melhorias com mais tempo" DEVE listar cada item de "Fora do escopo" do ROADMAP, com o ADR que explica o motivo, e NÃO DEVE listar o que as etapas já entregaram (origem: E5)
- **FR-008**: Nenhum arquivo versionado DEVE conter segredo, senha que não seja a padrão dos contêineres locais, caminho absoluto da máquina de quem desenvolveu nem endereço de e-mail pessoal

**Script de métricas**

- **FR-009**: O script DEVE somar, por branch de feature (000 a 006), os tokens de entrada, de saída, de leitura de cache e de criação de cache, o total, o tempo do agente e a espera humana, a partir das transcrições do Claude Code de uma pasta indicada
- **FR-010**: As definições de token, de tempo do agente, de espera humana e de tempo ocioso DEVEM estar escritas junto do resultado (com o limite de ociosidade de 30 minutos e a regra de atribuição de mensagem à branch), para quem lê poder refazer a conta
- **FR-011**: A mesma pasta de transcrições DEVE dar o mesmo resultado, byte a byte, em qualquer execução e em qualquer máquina
- **FR-012**: O script DEVE contar uma vez só a mensagem repetida e NÃO DEVE somar duas vezes o que a compactação de uma sessão resume
- **FR-013**: Os tokens de agentes auxiliares DEVEM entrar no total da branch e aparecer separados, e o tempo deles NÃO DEVE entrar no tempo do agente; o que não é de feature (a `main`, branches de documentação) DEVE ficar numa linha "fora de feature"
- **FR-014**: O script DEVE ler só campos de estrutura (branch, tipo da mensagem, horário, contagem de tokens) e NUNCA DEVE gravar, mostrar nem registrar texto de mensagem, entrada de ferramenta, caminho de máquina, nome de usuário ou identificador de sessão, nem em mensagem de erro
- **FR-015**: O script DEVE recusar uma pasta de transcrições que esteja dentro do repositório, DEVE sair com erro e sem alterar arquivo quando não encontra transcrição, e DEVE contar e informar as linhas que não conseguiu ler
- **FR-016**: O script DEVE completar em `docs/estudo-de-caso/metricas.md` as colunas de tokens, tempo do agente e espera humana de cada feature sem alterar as outras colunas, e DEVE escrever "sem transcrição" onde não há mensagem, nunca zero
- **FR-017**: O número de commits de cada feature DEVE vir do git (commits da branch da feature, sem o merge), e a tabela DEVE ficar sem "a medir" e sem "a contar no PR"

**Estudo de caso**

- **FR-018**: O estudo de caso DEVE trazer a leitura das métricas por feature: o que o agente entregou, com que retrabalho (falhas pegas na validação, tarefas do converge, erros do agente) e com quanta intervenção humana (gates, correções de instrução, decisões), com cada número citado e a fonte dele
- **FR-019**: A leitura DEVE dizer o que o estudo não consegue concluir (uma máquina, um agente, uma pessoa, números que dependem da definição de tempo e de token)
- **FR-020**: Os registros de intervenções e de prompts DEVEM ir até a 006, e o PR da feature DEVE listar os FR atendidos (constitution, princípio I)

### Key Entities *(include if feature involves data)*

Entidades principais.

- **Transcrição**: o arquivo de uma sessão do Claude Code, na máquina de quem desenvolveu. É entrada do script e nunca é publicada nem copiada.
- **Métrica da branch**: para uma branch de feature, os tokens por tipo, o total, o tempo do agente, a espera humana, o tempo ocioso e a contagem de mensagens lidas e ignoradas.
- **Definições do cálculo**: o texto que diz o que é token, tempo do agente, espera humana, tempo ocioso e como uma mensagem é atribuída a uma branch.
- **Leitura do estudo de caso**: o texto que interpreta as métricas por feature, com número e fonte, e os limites do estudo.

## Success Criteria *(mandatory)*

Critérios de sucesso. Seção obrigatória.

### Measurable Outcomes

Resultados mensuráveis.

- **SC-001**: Uma pessoa que nunca viu o projeto sobe a API e o Worker e envia o primeiro documento em até 15 minutos pelo README, nos dois caminhos, sem passo não escrito.
- **SC-002**: 100% dos links relativos do README e de `docs/estudo-de-caso/` levam a arquivo e título que existem.
- **SC-003**: As sete linhas da tabela de métricas (000 a 006) têm tokens, tempo do agente e espera humana, ou "sem transcrição" quando não há mensagem, e nenhuma linha tem "a medir" nem "a contar no PR".
- **SC-004**: Um texto marcante, um caminho de máquina e um nome de usuário postos de propósito numa transcrição de exemplo aparecem em zero lugares do que o script grava ou mostra.
- **SC-005**: 100% dos números citados na leitura do estudo de caso existem na fonte indicada e batem com ela.
- **SC-006**: A varredura dos arquivos versionados acha zero segredo, zero caminho de máquina e zero e-mail pessoal.
- **SC-007**: 100% dos itens de "Fora do escopo" do ROADMAP aparecem na seção de melhorias do README com o ADR.

## Assumptions

Premissas.

- O README já tem as quatro seções e os dois caminhos desde as features anteriores; esta feature os confere num clone novo, fecha o que falta e dá o texto final. Não é uma reescrita.
- As transcrições ficam na pasta do Claude Code da máquina de quem desenvolveu, uma sessão por arquivo, com a branch, o horário e a contagem de tokens em cada mensagem. O formato é o do Claude Code desta versão; um formato novo é tratado como linha ilegível.
- Tempo do agente é o tempo entre uma mensagem da pessoa (ou o resultado de uma ferramenta) e a resposta do agente; espera humana é o tempo entre o fim de um turno do agente e a mensagem seguinte da pessoa. O limite de ociosidade é de 30 minutos, e as definições exatas são fixadas no plano e escritas junto do resultado.
- As transcrições cobrem só as sessões que existem na máquina; o que não está nelas (trabalho feito antes de a transcrição existir, por exemplo) fica como "sem transcrição", e o estudo diz isso.
- A medição é de uma pessoa, um agente e uma máquina. A leitura descreve o que aconteceu neste projeto e não promete que se repita.
- Os números que a leitura cita vão entre crases, para um teste conferir cada um nas fontes; o texto em volta é interpretação e pode citar um número sem crases só se ele estiver na mesma frase.
- O resultado do script é público; a entrada, não. O repositório só guarda números, nomes de branch e as definições.
- O caminho sem Docker usa um PostgreSQL e um RabbitMQ que estejam na máquina como processos nativos (instalados por gerenciador de pacotes ou iniciados à mão). Esta máquina de desenvolvimento ainda não os tem, e instalá-los exige a autorização da pessoa.
- Fora do escopo: reescrever o histórico, publicar transcrições ou trechos delas, medir custo em dinheiro, comparar com outro projeto e CI.
