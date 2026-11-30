# Especificação da feature: Qualidade e performance

**Branch da feature**: `005-qualidade-e-performance`

**Criada em**: 2026-11-30

**Status**: Rascunho

**Entrada**: descrição do usuário: "Qualidade e performance (O1 do desafio). Um teste de carga simples mede o desempenho da ingestão e das consultas (envio, listagem, detalhe, resumo e download do XML) nas condições e limites de docs/arquitetura.md (Limites de desempenho): API em Release, PostgreSQL e RabbitMQ no Docker na mesma máquina, cerca de 100 mil documentos no banco, 20 usuários virtuais por 30 segundos por cenário, cada usuário com um sub próprio, falhando se um p95 passar do limite ou se a taxa de erro passar de 1%. Depois da carga, uma prova de integridade com 2 APIs e 2 Workers mostra que todo documento enviado durante a carga entra no resumo exatamente uma vez; a feature define como carregar a massa inicial e como a carga alcança as duas APIs. Uma matriz requisito → teste gerada a partir das propriedades Requisito dos testes. Auditoria de vulnerabilidades e de licenças das dependências. E os ajustes de contrato e operação da revisão externa (ROADMAP 005, intervenção 24), cada um com teste: envio que não é multipart/form-data, inclusive x-www-form-urlencoded, responde 415; o OpenAPI do POST /api/documents declara o arquivo multipart e as respostas; parâmetro de consulta desconhecido na lista e no resumo responde 400; a chave de busca pertence ao banco (README avisa e um teste prova o reenvio depois de reiniciar a API com a mesma chave); o docker-compose publica PostgreSQL e RabbitMQ só em 127.0.0.1; o README diz que só o Worker usa o RabbitMQ e traz a justificativa do PostgreSQL. Atualizar o status da 004 para feito no ROADMAP e no README. Fontes permitidas: docs/desafio.md, constitution, ROADMAP.md (005-qualidade-e-performance), docs/arquitetura.md, docs/adr/ e specs/001 a 004."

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

- Q: O que conta como erro na taxa de 1% da carga? → A: Toda resposta com status diferente do esperado no cenário (201 no envio, 200 nos demais), além de falha de conexão e tempo esgotado. Um 429 conta como erro, o que mantém verificável a regra de ritmo do envio.
- Q: Os usuários virtuais das consultas fazem pausa entre um pedido e outro? → A: Não. Cada usuário manda o próximo pedido assim que recebe a resposta, que é o caso mais pesado para o p95. O envio é a exceção, com o ritmo abaixo do limite por cliente (FR-006).
- Q: A carga passa a ser exigida em todo PR depois da 005? → A: Não. Ela roda na entrega da 005, com a evidência guardada, e depois por quem quiser medir. Não há CI no escopo, e o resultado depende da máquina.

## User Scenarios & Testing *(mandatory)*

Cenários de usuário e testes. Seção obrigatória.

### User Story 1 - Medir o desempenho da ingestão e das consultas (Priority: P1)

Quem avalia o projeto quer saber se a API aguenta uso concorrente. Um teste de carga roda, com um comando, os cinco cenários da arquitetura (envio, listagem, detalhe, resumo e download do XML) contra a API em Release, com cerca de 100 mil documentos no banco, e falha se o p95 de algum cenário passar do limite da arquitetura ou se a taxa de erro passar de 1%. O resultado real fica guardado com a descrição da máquina.

**Por que esta prioridade**: é o único item opcional do enunciado (O1) que ainda falta, e a arquitetura já fixou os limites que ele precisa provar.

**Teste independente**: carregar a massa inicial, rodar a carga e ler o resumo de cada cenário: p95, taxa de erro e se o limite passou. Baixar um limite de propósito e conferir que a carga falha.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** o ambiente de carga no ar com a massa inicial, **quando** a carga roda, **então** cada um dos cinco cenários roda com 20 usuários virtuais por 30 segundos, um depois do outro, e o resultado mostra o p95 e a taxa de erro de cada um.
2. **Dado** um cenário com p95 acima do limite da arquitetura ou com mais de 1% de erro, **quando** a carga termina, **então** ela sai com falha e diz qual cenário e qual limite.
3. **Dado** o cenário de envio, **quando** roda, **então** cada envio é um documento novo e nenhum envio é recusado pelo limite de envios por cliente.
4. **Dado** a carga terminada, **quando** se olha a evidência, **então** ela traz a saída real e a descrição da máquina, e nenhum token, chave ou dado pessoal.

---

### User Story 2 - Provar que nenhum documento se perde nem soma duas vezes sob carga (Priority: P1)

A carga roda com duas instâncias da API e dois Workers. Depois dela, uma verificação confere, pela própria API, que todo documento que a carga enviou e foi aceito entrou no resumo do dia exatamente uma vez, e que nada ficou parado no caminho.

**Por que esta prioridade**: o resumo idempotente e a publicação sem perda foram provados na 004 com poucos eventos. A arquitetura pede a mesma prova com processos em paralelo e volume.

**Teste independente**: rodar a carga com as quatro instâncias e conferir que a contagem e o valor do dia dos envios batem com os envios aceitos, sem evento pendente e sem mensagem nas filas de erro e de rejeitadas.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** a carga terminada, **quando** a verificação roda, **então** em até 2 minutos a quantidade de documentos do resumo do dia dos envios é igual à quantidade de envios aceitos como novos, e o valor total é igual à soma dos valores enviados.
2. **Dado** a verificação concluída, **quando** se olha o banco e o broker, **então** não há evento pendente, e as filas de erro e de rejeitadas estão vazias.
3. **Dado** um documento que não entrou ou entrou duas vezes, **quando** a verificação roda, **então** ela falha e mostra as duas contagens.
4. **Dado** as duas APIs no ar, **quando** a carga roda, **então** metade dos usuários virtuais usa cada API, e cada usuário fica sempre na mesma.

---

### User Story 3 - Corrigir o contrato apontado pela revisão externa (Priority: P1)

A revisão externa da 004 achou três desvios do contrato HTTP. Um envio em formulário URL-encoded responde 400 em vez do 415 que a 002 prometeu. O OpenAPI do envio não declara o arquivo, então a tela de navegação da API não consegue enviar um documento. E um parâmetro de consulta com o nome errado é ignorado em silêncio: quem escreve `issuerUF` recebe 200 com a lista sem o filtro.

**Por que esta prioridade**: são defeitos no contrato público já entregue, e o terceiro devolve dado diferente do pedido sem avisar.

**Teste independente**: enviar um formulário URL-encoded e conferir o 415; ler o documento OpenAPI e conferir o arquivo e as respostas do envio; pedir a lista e o resumo com um parâmetro desconhecido e conferir o 400.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um envio com `application/x-www-form-urlencoded`, mesmo com um campo `file`, **quando** chega, **então** a resposta é 415 com o código `envio.nao_multipart`, e nada é gravado.
2. **Dado** o documento OpenAPI, **quando** se lê o `POST /api/documents`, **então** ele declara o corpo `multipart/form-data` com o arquivo obrigatório `file` e as respostas 201, 200, 400, 401, 403, 409, 413, 415, 422 e 429.
3. **Dado** uma listagem ou um resumo com um parâmetro de consulta que o contrato não tem, **quando** chega, **então** a resposta é 400 com o código `consulta.parametro_desconhecido`, sem repetir o nome nem o valor do parâmetro.
4. **Dado** um parâmetro do contrato escrito com outra caixa, como `IssuerUf`, **quando** chega, **então** ele continua aceito como hoje.

---

### User Story 4 - Operar com segurança a partir do README (Priority: P2)

Quem roda o projeto segue o README. Ele precisa saber que a chave de busca pertence ao banco, que os contêineres locais usam a senha padrão e por isso só escutam na própria máquina, que só o Worker usa o RabbitMQ, por que o banco é o PostgreSQL e como rodar o teste de carga.

**Por que esta prioridade**: são riscos de operação apontados pela revisão externa, mas nenhum deles afeta o comportamento da API quando o projeto é rodado como o README manda hoje.

**Teste independente**: reiniciar a API com a mesma chave de busca no mesmo banco e reenviar um documento; ler o README e o arquivo do Docker Compose.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um documento gravado, **quando** a API reinicia com a mesma chave de busca e o mesmo arquivo é enviado de novo, **então** a resposta é 200 com o mesmo identificador, e a busca pelo CPF ou CNPJ do emitente continua encontrando o documento.
2. **Dado** o README, **quando** se lê a seção das chaves, **então** ele avisa que trocar a chave de busca num banco existente quebra a deduplicação e a busca por CPF e CNPJ, e que todas as instâncias usam a mesma chave.
3. **Dado** o arquivo do Docker Compose, **quando** os contêineres sobem, **então** o PostgreSQL, o RabbitMQ e o painel do RabbitMQ só aceitam conexão da própria máquina.
4. **Dado** o README, **quando** se lê, **então** ele diz que só o Worker usa o RabbitMQ, traz a justificativa do PostgreSQL, explica como rodar o teste de carga e não avisa mais dos defeitos já corrigidos.

---

### User Story 5 - Ver cada requisito ligado à sua prova e auditar as dependências (Priority: P2)

Quem revisa quer ver, num lugar só, cada requisito das features e a prova que o cobre: os testes, os scripts de carga e as verificações declaradas. E quer saber que nenhuma dependência tem vulnerabilidade conhecida nem licença fora da lista aprovada.

**Por que esta prioridade**: a rastreabilidade já é conferida a cada PR, mas só como contagem. A matriz e a auditoria fecham a qualidade antes da entrega da 006.

**Teste independente**: gerar a matriz e conferir que ela lista todos os requisitos com as provas; mudar um teste sem regenerar a matriz e ver a verificação falhar; rodar a auditoria e ler o resultado.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** os requisitos de todas as features, **quando** a matriz é gerada, **então** cada requisito aparece com cada teste, script de carga ou verificação declarada que o cita.
2. **Dado** uma matriz versionada que não bate com os testes atuais, **quando** a auditoria de rastreabilidade roda, **então** ela falha.
3. **Dado** as dependências da solução, **quando** a auditoria roda, **então** não há vulnerabilidade conhecida em pacote direto ou transitivo, e todas as licenças estão na lista aprovada.

---

### Edge Cases

Casos de borda.

- Máquina mais lenta que a de referência: um p95 pode passar do limite. A carga falha e diz qual. O ajuste é feito nesta feature (consulta, índice, configuração); mudar um limite exige ADR e a arquitetura atualizada, com aprovação da pessoa.
- Carga interrompida no meio: a próxima execução começa de um ambiente limpo, sem herdar documentos nem filas da anterior.
- Massa inicial já carregada: a carga recria o ambiente, e a mesma semente gera a mesma massa.
- Virada do minuto no limite de envios: a janela fixa deixa passar até o dobro na virada (ADR 17). O ritmo de cada usuário fica abaixo do limite mesmo sem contar com isso.
- Worker atrasado quando a carga termina: a verificação de integridade espera até 2 minutos antes de comparar.
- Envio repetido por erro da própria carga: daria 200 em vez de 201 e não somaria de novo. A verificação compara com os envios aceitos como novos (201), não com o total de pedidos.
- Envio com `multipart/mixed` ou sem tipo de conteúdo: 415, como o URL-encoded.
- Envio com `multipart/form-data` e parâmetros no tipo (`boundary`, `charset`): continua aceito.
- Parâmetro desconhecido sem valor (`?foo=`) ou com nome que parece um CPF: 400, e a resposta não repete o nome, porque ele pode trazer dado pessoal.
- Parâmetro conhecido repetido (`type=Nfe&type=Cte`): fora do escopo, segue como hoje.
- Detalhe e download do XML não têm parâmetros de consulta no contrato e ficam fora da regra do 400 nesta feature.
- Chave de busca trocada num banco existente: o README avisa. Detectar a troca na subida fica fora do escopo.
- Porta do contêiner ocupada por outro programa na máquina: as portas seguem configuráveis como hoje.

## Requirements *(mandatory)*

Requisitos. Seção obrigatória.

### Functional Requirements

Requisitos funcionais.

**Carga**

- **FR-001**: A carga DEVE rodar os cinco cenários da arquitetura (envio, listagem, detalhe, resumo e download do XML), um depois do outro, cada um com 20 usuários virtuais por 30 segundos, com um comando; nas consultas, cada usuário manda o próximo pedido assim que recebe a resposta, sem pausa (origem: O1; arquitetura: Limites de desempenho)
- **FR-002**: A carga DEVE falhar, com código de saída diferente de zero, se o p95 de um cenário passar do limite da arquitetura (envio 100 ms, listagem 200 ms, detalhe 50 ms, resumo 50 ms, download 50 ms) ou se a taxa de erro de um cenário passar de 1%, e DEVE dizer qual cenário e qual limite; erro é toda resposta com status diferente do esperado no cenário (201 no envio, 200 nos demais), além de falha de conexão e tempo esgotado (arquitetura: Limites de desempenho)
- **FR-003**: A carga DEVE rodar com a API compilada em Release, o PostgreSQL e o RabbitMQ em contêineres na mesma máquina, duas instâncias da API e dois Workers no ar durante todos os cenários, e pelo menos 100 mil documentos no banco antes do primeiro cenário (arquitetura: Limites de desempenho)
- **FR-004**: A massa inicial DEVE ser fictícia, sem nenhum dado de pessoa ou empresa real, e reproduzível (a mesma semente gera os mesmos documentos), DEVE ter os três tipos, pelo menos 10 UFs, emitentes e destinatários com CPF e com CNPJ e emissões espalhadas por pelo menos 30 dias, DEVE ter o XML cifrado com as chaves do ambiente de carga para o download funcionar, e NÃO DEVE deixar evento pendente para os Workers
- **FR-005**: Cada usuário virtual DEVE usar um token próprio, com `sub` próprio e os escopos do cenário, e DEVE ficar sempre na mesma instância da API, com metade dos usuários em cada uma
- **FR-006**: No cenário de envio, cada pedido DEVE ser um documento novo, com chave de acesso única e data de emissão num dia que não existe na massa inicial, e o ritmo de cada usuário DEVE ficar abaixo do limite de envios por cliente configurado, sem mudar esse limite (ADR 17)
- **FR-007**: As consultas da carga DEVEM usar documentos da massa inicial: a listagem com filtros que a arquitetura indexa, o detalhe e o download com identificadores existentes, o resumo com dias que têm documentos
- **FR-008**: A carga DEVE rodar num ambiente próprio, com banco e prefixo de filas próprios, sem tocar no banco nem nas filas de desenvolvimento, e DEVE recriar esse ambiente a cada execução
- **FR-009**: As chaves de cifra, a chave de busca e os tokens da carga DEVEM ser gerados para a execução e NÃO DEVEM ir para o repositório, para os logs nem para a evidência
- **FR-010**: A execução DEVE gravar na pasta de evidências da feature a saída real da carga (p95, taxa de erro e resultado de cada cenário, e o resultado da verificação de integridade) e a descrição da máquina (processador, memória, sistema e versões das ferramentas), sem nome de usuário, nome da máquina, token, chave nem dado pessoal

**Integridade**

- **FR-011**: Depois do último cenário, a verificação de integridade DEVE esperar até 2 minutos e então conferir, pela API, que a quantidade de documentos do resumo do dia dos envios é igual à quantidade de envios respondidos com 201, e que o valor total é igual à soma dos valores desses envios (arquitetura: Limites de desempenho)
- **FR-012**: A verificação de integridade DEVE conferir que não há evento pendente no banco e que as filas de erro e de rejeitadas do ambiente de carga estão vazias
- **FR-013**: A verificação de integridade DEVE falhar, com código de saída diferente de zero, quando uma das conferências não bate, e DEVE mostrar os valores esperados e os encontrados

**Contrato**

- **FR-014**: Um envio cujo tipo de conteúdo não é `multipart/form-data`, inclusive `application/x-www-form-urlencoded`, `multipart/mixed` e o envio sem tipo, DEVE responder 415 com o código `envio.nao_multipart`, sem ler o corpo nem gravar nada, na posição da ordem de verificações da 002 (origem: 002/FR-018; revisão externa, intervenção 24)
- **FR-015**: O documento OpenAPI DEVE declarar no `POST /api/documents` o corpo `multipart/form-data` com o campo obrigatório `file` em binário, as respostas 201 (com `Location`), 200, 400, 401, 403, 409, 413, 415, 422 e 429 (com `Retry-After`), o corpo de sucesso e o corpo de erro, para que a tela de navegação da API envie um arquivo (revisão externa, intervenção 24)
- **FR-016**: A listagem (`GET /api/documents`) e o resumo (`GET /api/summaries`) DEVEM responder 400 em ProblemDetails, com o código `consulta.parametro_desconhecido`, quando o pedido traz um parâmetro de consulta fora do contrato, e a resposta NÃO DEVE repetir o nome nem o valor do parâmetro; os nomes do contrato continuam aceitos sem diferença de caixa (revisão externa, intervenção 24)
- **FR-017**: Os contratos HTTP da 002, da 003 e da 004 DEVEM registrar as mudanças de FR-014 a FR-016, com a referência a esta feature

**Operação**

- **FR-018**: Depois de reiniciar a API com a mesma chave de busca e o mesmo banco, o reenvio do mesmo arquivo DEVE responder 200 com o mesmo identificador, e a busca pelo CPF e pelo CNPJ do emitente DEVE encontrar o documento, para chaves de acesso com CPF e com CNPJ (revisão externa, intervenção 24)
- **FR-019**: O README DEVE avisar que a chave de busca pertence ao banco: trocá-la num banco existente quebra a deduplicação e a busca por CPF e CNPJ, e todas as instâncias da API usam a mesma chave
- **FR-020**: O arquivo do Docker Compose DEVE publicar as portas do PostgreSQL, do RabbitMQ e do painel do RabbitMQ só no endereço da própria máquina (`127.0.0.1`), mantendo as portas configuráveis (revisão externa, intervenção 24)
- **FR-021**: O README DEVE dizer que só o Worker usa o RabbitMQ, trazer a justificativa do PostgreSQL do ADR 4, explicar como rodar a carga e onde fica o resultado, e DEVE tirar da seção Situação o aviso de cada defeito que esta feature corrige

**Matriz e auditoria**

- **FR-022**: A matriz requisito → prova DEVE listar cada requisito de `specs/` com cada teste (arquivo e nome), script de carga e verificação declarada que o cita, DEVE ser gerada pela ferramenta de rastreabilidade a partir das marcações já usadas pela constitution, e DEVE ficar versionada no repositório
- **FR-023**: A auditoria de rastreabilidade DEVE falhar quando a matriz versionada não bate com a que a ferramenta gera a partir do código atual
- **FR-024**: A auditoria das dependências DEVE confirmar zero vulnerabilidade conhecida nos pacotes diretos e transitivos de todos os projetos e todas as licenças na lista aprovada do ADR 21, e DEVE listar em `docs/dependencias.md` as imagens de contêiner e as ferramentas usadas fora dos pacotes (bancos, broker, carga), com versão fixa e licença
- **FR-025**: O resultado real da auditoria das dependências DEVE ficar na pasta de evidências da feature

### Key Entities *(include if feature involves data)*

Entidades principais.

- **Massa inicial**: os cerca de 100 mil documentos fictícios do ambiente de carga, gerados a partir de uma semente, com XML cifrado e sem evento pendente.
- **Cenário de carga**: um dos cinco tipos de pedido, com 20 usuários virtuais, 30 segundos e o limite do p95 da arquitetura.
- **Resultado da carga**: p95, taxa de erro e aprovação de cada cenário, o resultado da integridade e a descrição da máquina.
- **Matriz requisito → prova**: para cada requisito, as provas que o citam: testes, scripts de carga e verificações declaradas.

## Success Criteria *(mandatory)*

Critérios de sucesso. Seção obrigatória.

### Measurable Outcomes

Resultados mensuráveis.

- **SC-001**: Na máquina de referência registrada, os cinco cenários ficam dentro do limite do p95 da arquitetura, cada um com no máximo 1% de erro.
- **SC-002**: 100% dos documentos aceitos como novos durante a carga entram no resumo, cada um uma vez, em até 2 minutos depois do último cenário, com zero evento pendente e zero mensagem nas filas de erro e de rejeitadas.
- **SC-003**: Uma pessoa roda a carga completa (ambiente, massa inicial, cinco cenários e integridade) com um comando, seguindo o README, em até 20 minutos.
- **SC-004**: Cada um dos seis ajustes da revisão externa tem um teste automatizado ou uma verificação declarada que falhava antes da correção e passa depois.
- **SC-005**: A matriz cobre 100% dos requisitos das features 001 a 005, cada um com pelo menos uma prova.
- **SC-006**: A auditoria registra zero vulnerabilidade conhecida e 100% das licenças na lista aprovada.
- **SC-007**: Nenhum token, chave, senha que não seja a padrão dos contêineres locais, nome de usuário, nome da máquina ou dado pessoal aparece na evidência da carga ou da auditoria.

## Assumptions

Premissas.

- Os limites, as condições e a prova de integridade vêm de `docs/arquitetura.md` (Limites de desempenho). Esta feature define como a massa inicial é carregada e como a carga chega às duas APIs, como a arquitetura pede.
- A máquina de referência é a de desenvolvimento da pessoa. O resultado vale para ela e é registrado com a descrição dela. Outra máquina pode dar outro número.
- A carga não entra no `dotnet test` nem vira exigência dos PRs seguintes: ela roda por um comando próprio, documentado no README, na entrega da 005 e depois por quem quiser medir, e a evidência é a saída real dela. A ferramenta de rastreabilidade já reconhece os scripts de carga como prova (constitution, princípio II).
- Os tokens da carga são de desenvolvimento, como os da 001. A carga não mede o custo de um provedor de identidade real.
- O limite de envios é por instância da API (ADR 17). Com cada usuário preso a uma instância, o limite de cada usuário vale como em produção.
- Os documentos que a carga envia vão para um dia próprio, ausente da massa inicial, para a verificação de integridade comparar o resumo desse dia com os envios aceitos sem contar a massa.
- A massa inicial não passa pelo Worker: ela não deixa evento pendente, então o resumo dos dias dela não importa para a integridade.
- O código `consulta.parametro_desconhecido` é novo. O 400 com parâmetro desconhecido muda o comportamento de quem hoje manda um nome errado e recebe 200; a revisão externa tratou isso como defeito, e o contrato registra a mudança.
- As ferramentas fora dos pacotes (o k6, de licença AGPL-3.0, e as imagens do banco e do broker) rodam como processos separados: não são ligadas ao código nem distribuídas com ele, e a lista de licenças aprovadas do ADR 21 continua valendo só para pacotes.
- A chave e os tokens da carga ficam em variáveis de ambiente dos processos da execução, visíveis para quem tem acesso à máquina; o escopo é a máquina de desenvolvimento, com contêineres e portas só locais.
- As licenças dos pacotes já são conferidas por teste desde a 001 (ADR 21). A auditoria desta feature confirma o estado na entrega e acrescenta as imagens e ferramentas fora dos pacotes.
- Fora do escopo: limite de envios compartilhado entre instâncias, alertas de operação, detecção de troca da chave de busca na subida, carga contra ambiente que não seja o local.
