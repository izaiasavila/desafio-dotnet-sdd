# Especificação da feature: Processamento assíncrono dos documentos

**Branch da feature**: `004-processamento-assincrono`

**Criada em**: 2026-11-30

**Status**: Rascunho

**Entrada**: descrição do usuário: "Processamento assíncrono dos documentos recebidos. Um processo Worker publica no RabbitMQ os eventos DocumentReceived que a 002 gravou no outbox, uma vez por documento, e limpa os já publicados depois de um prazo. Um consumidor recebe cada evento e soma o documento no resumo diário, de forma idempotente. Falhas no consumo são tratadas com retries com espera crescente, fila de erro e reprocessamento só dos eventos válidos que esgotaram as tentativas, e o Worker reconecta ao broker. Quem tem o escopo de leitura consulta o resumo diário pela API. O Worker expõe health checks vivo e pronto. A API continua sem depender do RabbitMQ."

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

- Q: Como quem opera pede o reprocessamento da fila de erro: por um endpoint da API, por um modo de execução do Worker ou por uma ferramenta do broker? → A: Por um modo de execução do Worker, que move os eventos válidos de volta e termina. Não há endpoint na API, porque nenhum dos quatro escopos serve a uma operação de manutenção e um endpoint novo seria superfície de ataque sem pedido do enunciado. O teste não depende de plugin do broker.
- Q: O Worker publica o outbox e consome o resumo sempre juntos, ou cada papel pode ser desligado? → A: Sempre juntos, no mesmo processo, sem chave para ligar ou desligar um deles. Para ter mais capacidade, roda-se mais de um Worker, e os dois papéis já toleram isso (FR-003 e FR-009). Dois modos a configurar seriam duas combinações a testar sem ganho pedido.

## User Scenarios & Testing *(mandatory)*

Cenários de usuário e testes. Seção obrigatória.

### User Story 1 - Publicar os eventos dos documentos recebidos (Priority: P1)

Cada documento gravado deixa um evento esperando. Um processo separado da API, o Worker, publica esse evento no broker de mensagens, uma vez por documento, e só dá o evento por enviado depois que o broker confirma que o recebeu. Com o broker ou o Worker fora do ar, o envio de documentos continua, e os eventos esperam.

**Por que esta prioridade**: o enunciado pede publicar um evento a cada documento processado (R3). Sem a publicação, o evento que a 002 grava nunca sai e nada depois dele funciona.

**Teste independente**: gravar documentos, ligar o Worker e conferir que cada evento aparece uma vez na fila, com os cinco campos e nenhum a mais; derrubar o broker, gravar mais documentos e conferir que esperam; rodar dois Workers juntos.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** documentos gravados e eventos pendentes, **quando** o Worker roda, **então** cada evento é publicado uma vez, e só depois da confirmação do broker ele é marcado como enviado.
2. **Dado** um evento que o broker não consegue encaminhar a nenhuma fila, **quando** o Worker tenta publicá-lo, **então** ele continua pendente e será publicado de novo.
3. **Dado** dois Workers rodando ao mesmo tempo sobre os mesmos eventos pendentes, **quando** publicam, **então** cada evento é publicado por um só deles.
4. **Dado** o broker fora do ar, **quando** documentos são enviados pela API, **então** o envio responde normalmente, e os eventos esperam no banco até o broker voltar.
5. **Dado** eventos já enviados há mais tempo que o prazo de retenção, **quando** o Worker faz a limpeza, **então** eles são apagados, e os mais novos e os pendentes ficam.
6. **Dado** um Worker que cai depois da confirmação do broker e antes de marcar o evento, **quando** ele volta, **então** o evento sai de novo, e a entrega é pelo menos uma vez.

---

### User Story 2 - Somar cada documento uma vez só no resumo diário (Priority: P1)

Um consumidor recebe cada evento e soma o documento no resumo do dia: por data local da emissão, tipo e UF do emitente, a quantidade de documentos e o valor total. O mesmo evento duas vezes, inclusive o que volta da fila de erro, soma uma vez só, e eventos do mesmo dia que chegam juntos não perdem soma.

**Por que esta prioridade**: o enunciado pede um consumidor que faça algo útil com o evento (R3) e idempotência com reprocessamento seguro (R7). O resumo é o que dá sentido ao evento, e a garantia de soma única é o que o torna confiável.

**Teste independente**: publicar eventos de vários dias, tipos e UFs e conferir as somas; publicar o mesmo evento duas vezes; publicar muitos eventos do mesmo dia ao mesmo tempo.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um evento de um documento novo, **quando** o consumidor o processa, **então** o resumo do dia da emissão local, daquele tipo e daquela UF ganha mais um documento e o valor do documento, e só depois a mensagem é confirmada ao broker.
2. **Dado** um evento do mesmo documento que já foi somado, **quando** chega de novo (repetido pelo broker, republicado pelo outbox ou vindo da fila de erro), **então** o resumo não muda, e a mensagem é confirmada.
3. **Dado** vários eventos do mesmo dia, tipo e UF processados ao mesmo tempo, **quando** terminam, **então** o resumo tem a soma exata de todos, sem nenhuma perdida.
4. **Dado** um documento que depois é excluído, **quando** o resumo é conferido, **então** ele continua contado, porque foi recebido naquele dia.
5. **Dado** uma falha ao gravar a soma, **quando** o processamento é desfeito, **então** nem o registro do documento como somado nem o resumo mudam, e a mensagem não é confirmada.

---

### User Story 3 - Consultar o resumo diário (Priority: P2)

Quem tem o escopo de leitura consulta pela API o resumo de um dia: para cada tipo e UF do emitente, quantos documentos chegaram e o valor total, e o total do dia.

**Por que esta prioridade**: sem a consulta, o resumo existe mas ninguém o usa. Fica depois das duas primeiras porque depende de haver resumo para consultar.

**Teste independente**: com um resumo conhecido, consultar um dia com documentos, um dia sem documentos, uma data inválida e sem o escopo.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um dia com documentos somados, **quando** quem tem `documents:read` consulta esse dia, **então** a resposta é 200 com uma linha por tipo e UF, com a quantidade e o valor total de cada, e o total do dia.
2. **Dado** um dia sem nenhum documento, **quando** é consultado, **então** a resposta é 200 com a lista vazia e totais zero.
3. **Dado** uma data ausente ou fora do formato, ou uma UF desconhecida, **quando** a consulta chega, **então** a resposta é 400 com o motivo, sem citar o valor.
5. **Dado** o filtro opcional de UF do emitente, **quando** a consulta chega, **então** só as linhas daquela UF voltam, e o total do dia é o dessas linhas.
4. **Dado** um pedido sem token ou sem o escopo de leitura, **quando** chega, **então** a resposta é 401 ou 403, e nada é lido.

---

### User Story 4 - Tratar as falhas no consumo sem perder evento (Priority: P2)

Quando o processamento de um evento falha, ele não volta à fila na hora nem é descartado: espera um tempo crescente e tenta de novo, e depois de esgotar as esperas vai para uma fila de erro, de onde não se perde. Uma mensagem que não segue o contrato do evento vai direto para a fila de erro, sem o corpo.

**Por que esta prioridade**: o enunciado pede resiliência no consumo, com retries e backoff (R8). Sem isso, uma falha passageira ou uma mensagem estranha trava ou perde o resumo.

**Teste independente**: forçar falhas passageiras e permanentes no processamento, publicar mensagens fora do contrato e conferir onde cada uma termina, quanto esperou e o que carrega.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** uma falha passageira no processamento, **quando** a mensagem é tentada de novo depois da espera, **então** ela é somada uma vez e sai do fluxo de espera.
2. **Dado** uma falha que se repete, **quando** as três esperas (10 segundos, 1 minuto e 5 minutos por padrão) se esgotam, **então** a mensagem vai para a fila de erro com o contador de tentativas e os dados originais, e a original é confirmada.
3. **Dado** uma mensagem com JSON inválido, campo faltando ou tipo desconhecido, **quando** chega, **então** ela vai direto para a fila de erro, sem esperas e sem o corpo, só com o identificador, o tipo, o motivo e o momento.
4. **Dado** um identificador ou um tipo de mensagem fora do formato esperado, **quando** a mensagem é rejeitada, **então** o Worker grava os seus próprios valores no lugar dos que vieram de fora.
5. **Dado** o envio da cópia para a espera ou para a fila de erro sem a confirmação do broker, ou devolvido por falta de rota, **quando** isso acontece, **então** a original não é confirmada e volta para a fila.
6. **Dado** um Worker que cai entre confirmar a cópia e confirmar a original, **quando** a mensagem chega duas vezes, **então** o resumo soma uma vez só.

---

### User Story 5 - Reprocessar o que esgotou as tentativas (Priority: P2)

Quem opera o sistema devolve ao fluxo normal os eventos válidos que esgotaram as tentativas, depois de corrigir a causa. As mensagens rejeitadas por contrato não voltam: elas ficam onde estão.

**Por que esta prioridade**: sem reprocessar, a fila de erro vira um depósito. Fica depois do tratamento de falhas, porque depende dele.

**Teste independente**: deixar eventos válidos e mensagens rejeitadas na fila de erro, corrigir a causa, reprocessar e conferir que só os válidos voltaram e foram somados uma vez.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** eventos válidos que esgotaram as tentativas e a causa já corrigida, **quando** quem opera roda o Worker no modo de reprocessamento, **então** eles voltam para a fila do resumo, o modo termina e eles são somados pelo Worker em funcionamento.
2. **Dado** mensagens rejeitadas por contrato na fila de erro, **quando** o reprocessamento roda, **então** elas permanecem na fila de erro.
3. **Dado** um evento reprocessado que já tinha sido somado antes, **quando** ele chega de novo, **então** o resumo não muda.
4. **Dado** o reprocessamento interrompido no meio, **quando** ele roda de novo, **então** nenhuma mensagem se perde, e as já devolvidas não se duplicam além do que a soma única absorve.

---

### User Story 6 - Subir, reconectar e informar a saúde do Worker (Priority: P2)

O Worker sobe mesmo que o broker ainda não esteja pronto, e fica tentando até conseguir. Se a conexão cai depois, ele volta sozinho. Ele diz, em dois endereços simples, se está vivo e se está pronto. Com configuração inválida, ele não sobe e diz qual chave está errada. Ao subir junto com a API, cada migration é aplicada uma vez só.

**Por que esta prioridade**: o enunciado pede confiabilidade do consumo (R8), e quem opera precisa saber o estado do processo. Sem isso o Worker é uma caixa-preta que só se descobre quebrada pelo atraso do resumo.

**Teste independente**: subir o Worker sem o broker e depois ligar o broker; reiniciar o broker no meio do consumo; consultar vivo e pronto com cada dependência fora; subir o Worker com configuração inválida; subir API e Worker juntos sobre um banco vazio.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** o broker fora do ar na subida do Worker, **quando** o broker volta, **então** o Worker conecta, publica os eventos pendentes e consome, sem reinício manual.
2. **Dado** o broker reiniciado com o Worker em funcionamento, **quando** a conexão cai e volta, **então** o consumo e a publicação retomam sozinhos, sem perder evento.
3. **Dado** o Worker em funcionamento, **quando** o endereço de vivo é consultado, **então** a resposta é 200, sem testar nenhuma dependência.
4. **Dado** o banco ou o broker fora do ar, **quando** o endereço de pronto é consultado, **então** a resposta é 503 em até 5 segundos, e o corpo diz só o estado, sem detalhe.
5. **Dado** uma chave de configuração ausente ou inválida, **quando** o Worker sobe, **então** ele termina em até 10 segundos com a mensagem que cita a chave e a regra, nunca o valor.
6. **Dado** a API e o Worker subindo juntos sobre um banco vazio, **quando** as duas aplicam o esquema, **então** cada migration é aplicada uma vez e nenhum dos dois falha.

---

### Edge Cases

Casos de borda.

- Dois eventos diferentes do mesmo documento (mesma identificação do documento, mensagens com identificadores diferentes) somam uma vez só: a unicidade é pelo documento, não pela mensagem.
- Um evento com data de emissão, tipo ou UF fora do contrato, ou com valor negativo ou fora do formato, é rejeitado por contrato e vai à fila de erro sem o corpo.
- Um evento válido para um dia sem resumo cria a linha do dia, tipo e UF com ele, sem depender de ela existir antes.
- O valor total do resumo de um dia comporta a soma de qualquer volume que a API aceite nesse dia.
- Eventos de dias diferentes, tipos diferentes ou UFs diferentes nunca se misturam numa linha.
- Um evento que espera numa fila de espera sobrevive à reinicialização do Worker, e mudar os tempos de espera na configuração não perde a mensagem que está esperando.
- Se o prazo de retenção dos eventos enviados for menor que o tempo que uma mensagem leva para voltar da fila de erro, a idempotência continua valendo, porque ela é do resumo e não do outbox.
- Um Worker parado por horas acumula eventos pendentes, e ao voltar publica todos, em ordem de gravação sempre que possível, sem exigir a ordem para o resultado.
- O endereço de vivo continua respondendo 200 mesmo com o banco e o broker fora do ar.
- A API sobe, recebe e consulta sem o broker e sem o Worker.
- Uma consulta de resumo para uma data muito antiga ou muito futura responde 200 com a lista vazia.

## Requirements *(mandatory)*

Requisitos. Seção obrigatória.

### Functional Requirements

Requisitos funcionais.

- **FR-001**: O Worker DEVE publicar no broker cada evento pendente do outbox, com o corpo de cinco campos da 002 e as propriedades da mensagem (identificador único, tipo `DocumentReceived`, `application/json` e entrega persistente), e NÃO DEVE incluir nenhum campo a mais (origem: R3, ADR 9, ADR 10)
- **FR-002**: O Worker DEVE marcar um evento como enviado só depois da confirmação do broker, e DEVE manter pendente o evento que o broker confirma mas não consegue encaminhar a nenhuma fila (origem: ADR 9)
- **FR-003**: Dois Workers rodando juntos NÃO DEVEM publicar o mesmo evento pendente ao mesmo tempo, e a entrega DEVE ser pelo menos uma vez quando o Worker cai entre a confirmação e a marcação (origem: ADR 9, arquitetura: Concorrência e integridade)
- **FR-004**: O Worker DEVE apagar os eventos já enviados depois de um período de retenção configurável, sem tocar nos pendentes nem nos enviados dentro do prazo, e dois Workers apagando ao mesmo tempo NÃO DEVEM falhar: o segundo simplesmente não acha o que o primeiro já apagou (origem: ADR 9)
- **FR-005**: A API NÃO DEVE depender do broker nem do Worker: com qualquer um fora do ar, o envio, a consulta e a gerência de documentos continuam (origem: ADR 9)
- **FR-006**: O consumidor DEVE somar cada documento no resumo da data local da emissão, do tipo e da UF do emitente, guardando a quantidade de documentos e o valor total, sem consultar o documento e sem decifrar nada (origem: R3, ADR 10, ADR 11, ADR 15)
- **FR-007**: A soma de um documento no resumo e o registro dele como somado DEVEM acontecer juntos ou nenhum dos dois, e a mensagem só DEVE ser confirmada ao broker depois disso (origem: ADR 11)
- **FR-008**: O mesmo documento DEVE somar uma vez só, qualquer que seja o número de vezes que o evento chegue (repetição do broker, nova publicação do outbox ou volta da fila de erro), e o registro de documentos já somados DEVE guardar só o identificador do documento e NÃO DEVE ser limpo (origem: R7, ADR 11)
- **FR-009**: Eventos do mesmo dia, tipo e UF processados ao mesmo tempo NÃO DEVEM perder nenhuma soma (origem: ADR 11, arquitetura: Concorrência e integridade)
- **FR-010**: O resumo NÃO DEVE diminuir quando um documento é excluído, e o valor total de cada linha e do dia DEVE ser exato de ponta a ponta (gravado, somado, lido e respondido) até 26 dígitos inteiros e 2 decimais; esse é o limite de negócio do resumo, que comporta a soma de qualquer volume diário que a API aceite (origem: ADR 11, arquitetura: Dados guardados)
- **FR-011**: A API DEVE responder o resumo de um dia a quem tem o escopo de leitura, com uma linha por tipo e UF (quantidade e valor total) e o total do dia, e DEVE aceitar o filtro opcional da UF do emitente, que limita as linhas e o total a essa UF, e 200 com a lista vazia e totais zero para um dia sem documentos (origem: R3, arquitetura: Contrato público)
- **FR-012**: A consulta do resumo DEVE exigir a data no formato `AAAA-MM-DD`, e uma data ausente ou fora do formato, ou uma UF fora das 27, DEVE responder 400 com o motivo, sem citar o valor; sem token DEVE responder 401 e sem o escopo, 403 (origem: ADR 13, ADR 16)
- **FR-013**: Uma falha no processamento de um evento válido DEVE levá-lo a uma espera crescente (10 segundos, 1 minuto e 5 minutos por padrão, configuráveis) e depois de volta ao fluxo, sem descartá-lo e sem devolvê-lo à fila na hora; o evento é tentado uma vez e mais uma depois de cada espera (quatro tentativas com as esperas padrão) (origem: R8, ADR 12)
- **FR-014**: Esgotadas as esperas, o evento DEVE ir para a fila de erro com o corpo original, o contador de tentativas e só os cabeçalhos conhecidos (identificador, tipo, tipo de conteúdo, contador e o número de sequência que o cliente do broker acrescenta para casar a confirmação com a publicação), e toda cópia para espera ou erro DEVE descartar qualquer outro cabeçalho que a mensagem tenha trazido (origem: R8, R6, ADR 10, ADR 12)
- **FR-015**: A mensagem original só DEVE ser confirmada depois que o broker confirmar a publicação da cópia, e sem retorno por falta de rota; sem as duas condições, a original DEVE voltar para a fila (origem: ADR 12)
- **FR-016**: Uma mensagem fora do contrato (JSON inválido, campo faltando ou a mais, tipo desconhecido, valor fora do formato, corpo acima de 4 KiB) DEVE ir direto para a fila de erro, sem esperas e sem o corpo, só com o identificador, o tipo, o motivo (um código de uma lista fechada, sem nome de campo nem valor) e o momento (origem: R8, ADR 10, ADR 12)
- **FR-017**: Em qualquer cópia (rejeitada, espera ou erro), o Worker só DEVE copiar o identificador da mensagem se ele for um GUID, e o tipo só se for `DocumentReceived`; senão DEVE gravar um identificador próprio e o tipo `unknown`. Um identificador ou tipo livre, mesmo só com letras e dígitos, pode ser um CPF ou um nome (origem: ADR 10, ADR 12)
- **FR-018**: O reprocessamento DEVE ser pedido por um modo de execução do Worker, que termina quando acaba, e não por um endpoint da API, e DEVE mover de volta para o fluxo do resumo só os eventos válidos que esgotaram as tentativas, e as mensagens rejeitadas por contrato DEVEM ficar na fila de erro (origem: ADR 12)
- **FR-019**: O reprocessamento NÃO DEVE perder mensagem se for interrompido, e um evento reprocessado que já foi somado NÃO DEVE alterar o resumo (origem: ADR 11, ADR 12)
- **FR-020**: Só o consumo DEVE tentar de novo: o acesso ao banco NÃO DEVE repetir por conta própria, para as tentativas não se multiplicarem (origem: ADR 12)
- **FR-021**: Na subida, o Worker DEVE tentar conectar ao broker até conseguir, e uma conexão que cai depois DEVE ser recuperada sozinha, com o consumo e a publicação retomando sem reinício manual (origem: R8, ADR 12)
- **FR-022**: O Worker DEVE expor um endereço de vivo, que responde 200 enquanto o processo roda sem testar dependências, e um de pronto, que testa o banco e a conexão com o broker e responde 503 se qualquer um falhar, ambos anônimos, só com o estado e em texto simples (origem: ADR 20)
- **FR-023**: O Worker DEVE validar a configuração na subida e terminar com a mensagem `Configuração inválida: <chave>: <regra>`, sem o valor, quando uma chave estiver ausente ou inválida; a falta do broker NÃO DEVE contar como configuração inválida (origem: ADR 18)
- **FR-024**: A API e o Worker subindo juntos sobre um banco vazio DEVEM aplicar cada migration uma vez só, sem falha em nenhum dos dois (origem: ADR 4, arquitetura: Concorrência e integridade)
- **FR-025**: Nada do que o Worker publica (esperas, erro e rejeitadas) e nada do que ele registra em log DEVE conter CPF, CNPJ, chave de acesso, nome, endereço, chave de cifra, a URI de conexão com o broker ou corpo de mensagem rejeitada; o log só DEVE trazer identificadores, o motivo da rejeição, contadores e durações (origem: R6, ADR 10, ADR 12)
- **FR-026**: A mensagem DEVE sobreviver à reinicialização do Worker, tanto a que espera quanto a que está na fila de erro (origem: R8, ADR 12)
- **FR-027**: O Worker DEVE ser um processo próprio, com a mesma versão e o mesmo contrato do evento que a API, publicados juntos (origem: arquitetura: Visão geral, ADR 11)
- **FR-028**: As cinco camadas e a regra de que a API e o Worker não se referenciam DEVEM continuar valendo e conferidas por teste de arquitetura (origem: O2, arquitetura: Camadas)
- **FR-029**: A documentação DEVE trazer como subir e usar o Worker, a consulta do resumo com exemplo de requisição e resposta, e como reprocessar a fila de erro (origem: R9)
- **FR-030**: Uma mensagem que esgota o limite de entregas do broker na fila do resumo (por exemplo, depois de quedas repetidas do Worker com a mensagem sem confirmação) DEVE ir para a fila de erro, de onde o reprocessamento a devolve, e NÃO DEVE ser descartada; as filas de erro e de rejeitadas NÃO DEVEM ter limite de entregas (origem: R8, ADR 12)

### Key Entities *(include if feature involves data)*

Entidades principais. Inclua se a feature envolve dados.

- **Evento a publicar**: o evento `DocumentReceived` que a 002 grava no outbox. Ganha o momento em que foi enviado, e é apagado depois do prazo de retenção.
- **Mensagem**: o evento no broker, com identificador único, tipo e o corpo de cinco campos. Pode estar na fila do resumo, numa fila de espera ou na fila de erro.
- **Resumo do dia**: a linha de um dia (data local da emissão), de um tipo e de uma UF do emitente, com a quantidade de documentos e o valor total. Não tem dado pessoal.
- **Documento já somado**: o registro, só do identificador do documento, de que ele já entrou no resumo. Nunca é limpo.
- **Fila de erro**: onde ficam a mensagem que esgotou as tentativas (com os dados originais) e a mensagem rejeitada por contrato (só com identificador, tipo, motivo e momento). São duas filas, uma para cada caso, para o reprocessamento mexer só na primeira (`plan.md`, Descobertas).
- **Espera**: cada uma das filas de espera, com um tempo que cresce, de onde a mensagem volta ao fluxo.
- **Estado do Worker**: vivo e pronto, o que os endereços de saúde informam.

## Success Criteria *(mandatory)*

Critérios de sucesso. Seção obrigatória.

### Measurable Outcomes

Resultados mensuráveis.

- **SC-001**: De 200 documentos enviados com o Worker rodando, 100% entram no resumo, cada um uma vez, com a quantidade e o valor total exatos por dia, tipo e UF.
- **SC-002**: Em 20 repetições de 50 eventos pendentes publicados por dois Workers juntos, cada evento é publicado por um só deles e aparece uma vez na fila.
- **SC-003**: Em 20 repetições, o mesmo evento entregue duas ou mais vezes, inclusive vindo da fila de erro, soma uma vez só.
- **SC-004**: Em 20 repetições de 10 eventos simultâneos do mesmo dia, tipo e UF, a soma final é exata, sem nenhuma perdida.
- **SC-005**: Com o broker fora do ar na subida, o Worker conecta e publica os eventos pendentes em até 30 segundos depois que o broker volta, sem intervenção.
- **SC-006**: Um evento cuja falha não passa chega à fila de erro depois de esgotar as esperas configuradas, em 100% dos casos testados, com esperas encurtadas no teste.
- **SC-007**: Todas as mensagens rejeitadas por contrato do catálogo de teste chegam à fila de erro sem o corpo, e nenhuma volta no reprocessamento.
- **SC-008**: Depois de um fluxo completo com documentos de pessoa física e mensagens inválidas, nada do que o Worker publicou (esperas, erro e rejeitadas) nem nada do que ele registrou contém o CPF, o CNPJ, a chave de acesso ou o corpo de uma mensagem rejeitada.
- **SC-009**: Com o banco ou o broker fora do ar, o endereço de pronto responde 503 em até 5 segundos, e o de vivo continua em 200.
- **SC-010**: O resumo de um dia responde dentro do limite de desempenho de `docs/arquitetura.md`, medido na 005.

## Assumptions

Premissas.

- Os escopos e a validação do token vêm da 001, o outbox e o evento vêm da 002, e a data local da emissão vem da 002 e do ADR 15. Esta feature só os usa.
- A entrega é pelo menos uma vez, com efeito único no resumo. A ordem dos eventos não importa para o resultado.
- O prazo de retenção dos eventos enviados tem padrão de 7 dias e é configurável.
- O reprocessamento é uma operação de quem opera o sistema, feita pelo próprio Worker por um modo de execução, e não por um endpoint da API: não existe escopo para ela. O plano define o nome do modo e o que ele imprime.
- O Worker publica e consome sempre juntos, no mesmo processo. Mais capacidade vem de rodar mais Workers.
- A fila de erro não tem alarme nem painel próprio: quem opera a consulta pelo painel do broker. Um alarme fica como melhoria (ADR 12).
- Uma falha que dura mais que a soma das esperas deixa o evento na fila de erro até alguém reprocessar.
- Não há compromisso de compatibilidade com outra implementação do desafio: os nomes de parâmetros, o formato do resumo e as filas seguem esta spec e `docs/arquitetura.md`.
- A garantia de não haver dado pessoal vale para o que o Worker publica e registra. O que chega à fila de entrada depende de quem tem acesso ao broker (premissa abaixo).
- Esta feature não muda o contrato do evento, o upload nem a gerência de documentos da 002 e da 003.
- Um documento excluído continua no resumo, porque o resumo conta documentos recebidos (ADR 11).
- Não há retry no acesso ao banco, nem fila de erro para os eventos pendentes do outbox: o broker fora do ar é o único motivo esperado para um evento ficar pendente (ADR 9).
- As filas de erro e de rejeitadas não têm limite de tamanho nem de tempo. Um excesso de mensagens inválidas pode encher o disco do broker, e quem opera acompanha pelo painel do broker. O risco é aceito, sem alarme (ADR 12).
- Quem publica no broker é quem tem credencial dele, e o acesso ao broker é restrito a quem opera. A validação do contrato é a defesa contra a mensagem estranha, não contra um publicador malicioso com acesso total.
- O teste de carga e os limites de desempenho são da 005. A prova de integridade com duas APIs e dois Workers também.
