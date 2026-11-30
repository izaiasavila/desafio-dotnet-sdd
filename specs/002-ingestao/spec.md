# Especificação da feature: Ingestão de documentos

**Branch da feature**: `002-ingestao`

**Criada em**: 2026-11-30

**Status**: Rascunho

**Entrada**: descrição do usuário: "002-ingestao. Quem integra envia um XML de NF-e, CT-e ou NFS-e e o sistema grava o documento uma vez só, protegido, com o evento pronto para sair."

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

- Q: O sistema deve conferir o tipo de conteúdo declarado na parte `file` do multipart? → A: Não. Vale o que o arquivo contém: um arquivo que não é XML responde 422 pelo conteúdo, qualquer que seja o tipo declarado. Clientes e ferramentas declaram tipos diferentes para o mesmo XML (por exemplo `application/xml`, `text/xml` ou `application/octet-stream`), e conferir isso só criaria recusas sem ganho de segurança.
- Q: Quais pedidos contam no limite de envios por cliente? → A: Só os de clientes autenticados com o escopo de escrita, inclusive os que depois são recusados por erro de conteúdo. Pedido sem token (401) ou sem o escopo (403) não conta. O limite protege o banco, e esses pedidos nem chegam a ele.

## User Scenarios & Testing *(mandatory)*

Cenários de usuário e testes. Seção obrigatória.

### User Story 1 - Enviar um documento e tê-lo gravado uma vez só (Priority: P1)

Um sistema cliente envia o XML de uma NF-e, de um CT-e ou de uma NFS-e. O sistema lê o documento, grava os dados e devolve o identificador. Se o mesmo arquivo chega de novo, devolve o mesmo identificador sem gravar de novo. Se outro conteúdo chega com a mesma chave de acesso, recusa.

**Por que esta prioridade**: sem receber e guardar o documento, nada do resto do sistema existe. A garantia de gravar uma vez só (R7) vale já na primeira entrega, porque reenvio por timeout é o caso normal de quem integra.

**Teste independente**: enviar cada um dos três XMLs de exemplo, depois reenviar o mesmo arquivo, depois enviar um conteúdo diferente com a mesma chave, e conferir os status, os identificadores e que existe um documento só.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um token com o escopo de escrita e o XML de uma NF-e válida, **quando** o cliente envia o arquivo, **então** a resposta é 201 com o cabeçalho `Location` e um corpo com o identificador, o tipo, a chave de acesso e `created` verdadeiro.
2. **Dado** o mesmo para um CT-e e para uma NFS-e, **quando** o cliente envia cada arquivo, **então** a resposta é 201, com o tipo correspondente no corpo.
3. **Dado** um documento já gravado, **quando** o cliente envia o mesmo arquivo de novo, **então** a resposta é 200 com o mesmo identificador, `created` falso, e nada é gravado.
4. **Dado** um documento já gravado, **quando** o cliente envia um arquivo de conteúdo diferente com a mesma chave de acesso, **então** a resposta é 409 e nada é gravado.
5. **Dado** vários envios simultâneos do mesmo arquivo novo, **quando** todos terminam, **então** existe um documento só, existe um evento só, e cada envio recebeu 201 (o primeiro) ou 200 (os demais) com o mesmo identificador.
6. **Dado** um token sem o escopo de escrita, ou sem token, **quando** o cliente envia um arquivo, **então** a resposta é 403 ou 401 e nada é gravado.
7. **Dado** que a gravação falha no meio, **quando** o envio termina, **então** não ficam um documento sem evento, um evento sem documento nem um conteúdo guardado pela metade.

---

### User Story 2 - Recusar com clareza o que não é aceito (Priority: P1)

Quando o envio está errado, o cliente recebe um erro no formato único, com o motivo, e nada é gravado. Cada tipo de erro tem um status só: arquivo grande demais, envio sem multipart, campo `file` ausente, XML inválido, modelo fiscal não aceito.

**Por que esta prioridade**: quem integra descobre os próprios erros pelas respostas. Um 500 para um XML ruim ou um 201 para um documento que o sistema não sabe ler seriam piores que a falta de recurso.

**Teste independente**: enviar um catálogo de arquivos inválidos e conferir o status e o motivo de cada um.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um arquivo de mais de 1 MiB, **quando** o cliente o envia, **então** a resposta é 413 em ProblemDetails, e um arquivo de exatamente 1 MiB é aceito se o conteúdo for válido.
2. **Dado** um envio que não é multipart, **quando** chega, **então** a resposta é 415.
3. **Dado** um multipart sem o campo `file`, ou com o campo vazio, **quando** chega, **então** a resposta é 400 com o motivo.
4. **Dado** um XML mal formado, ou com declaração de DTD ou de entidade externa, **quando** o cliente o envia, **então** a resposta é 422 e o sistema não resolve nenhum recurso externo.
5. **Dado** uma NFC-e (modelo 65), um CT-e OS (modelo 67), um XML de evento fiscal ou qualquer raiz ou namespace que não seja dos três leiautes, **quando** o cliente o envia, **então** a resposta é 422 com o motivo.
6. **Dado** um XML dos três leiautes com um campo obrigatório ausente ou fora do formato (série, número, data de emissão sem fuso, valor com formato errado, UF desconhecida, CPF ou CNPJ mal formado, chave de acesso mal formada), **quando** o cliente o envia, **então** a resposta é 422 apontando o campo.
7. **Dado** qualquer um desses erros, **quando** a resposta é enviada, **então** nada foi gravado, e o corpo do erro não traz o conteúdo do XML nem dado pessoal.

---

### User Story 3 - Dados pessoais protegidos desde a gravação (Priority: P2)

O XML fiscal traz CPF, nomes e endereços. O sistema guarda o XML inteiro cifrado, e fora dele o CPF existe só de duas formas: um valor de busca que não revela o número e uma forma mascarada. A chave de acesso, que pode conter CPF, segue a mesma regra. Nada disso aparece em log.

**Por que esta prioridade**: o enunciado pede boas práticas com dados sensíveis (R6), e o que for gravado em claro agora é difícil de corrigir depois. Fica abaixo da gravação em si, porque a proteção só tem sentido sobre o que foi gravado.

**Teste independente**: enviar os exemplos com pessoa física, inspecionar tudo o que foi gravado e tudo o que foi registrado em log, e procurar o CPF.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um documento gravado, **quando** se inspeciona o armazenamento, **então** o XML recebido está cifrado, separado dos dados do documento, e junto dele consta qual chave o cifrou.
2. **Dado** um conteúdo cifrado, **quando** ele é decifrado com a chave indicada, **então** o resultado é idêntico ao arquivo recebido, byte a byte, e um conteúdo copiado para outro documento não decifra.
3. **Dado** um documento cujo emitente ou segundo participante é pessoa física, **quando** se inspeciona o armazenamento fora do XML cifrado, **então** o CPF não aparece: há só o valor de busca e a forma mascarada.
4. **Dado** uma chave de acesso de NF-e ou CT-e com CPF nas posições 7 a 20, ou com `000` nas posições 7 a 9, ou de NFS-e com `1` na posição 9, **quando** o documento é gravado e a resposta é enviada, **então** a chave guardada para exibição e a da resposta estão mascaradas nas posições do documento do emitente.
5. **Dado** uma chave de acesso que contém CNPJ, **quando** o documento é gravado, **então** a chave é guardada e devolvida em claro.
6. **Dado** o mesmo CPF ou CNPJ escrito com ou sem pontuação, **quando** o documento é gravado, **então** o valor de busca é o mesmo.
7. **Dado** qualquer envio, aceito ou recusado, **quando** se examinam os logs, **então** não aparecem o XML, a chave de acesso, CPF, CNPJ, nome nem a chave de cifra, só identificadores e a identidade de quem chamou.

---

### User Story 4 - O evento fica pronto para sair com o documento (Priority: P2)

Cada documento gravado gera um evento `DocumentReceived`, gravado na mesma transação do documento. O evento leva só o necessário para o resumo diário e nenhum dado pessoal. Nesta feature nada é publicado: o evento fica guardado, esperando a 004.

**Por que esta prioridade**: o enunciado pede um evento por documento processado (R3). Gravar o evento junto do documento é o que impede o documento ficar fora do resumo se o sistema cair no meio. Entra agora porque mudar a gravação depois custaria retrabalho.

**Teste independente**: enviar documentos e conferir que cada um tem exatamente um evento guardado, com os cinco campos e nenhum a mais.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um documento recém-gravado, **quando** se consulta o evento guardado, **então** existe um só, com identificador do documento, tipo, data local da emissão, UF do emitente e valor, e nenhum outro campo.
2. **Dado** um reenvio idêntico ou um envio recusado, **quando** termina, **então** nenhum evento novo foi guardado.
3. **Dado** um documento de pessoa física, **quando** se examina o evento, **então** ele não contém CPF, chave de acesso, nome nem endereço.
4. **Dado** um documento gravado, **quando** a API está sem o broker, **então** o envio funciona do mesmo jeito, porque a API não fala com o broker.

---

### User Story 5 - Limite de envios por cliente (Priority: P2)

Um sistema com defeito que reenvia o mesmo lote sem parar não pode ocupar o banco e deixar os outros clientes lentos. Cada cliente, identificado pelo seu token, tem um limite de envios por minuto. Acima dele, recebe 429 e a indicação de quando tentar de novo.

**Por que esta prioridade**: protege a disponibilidade para todos os clientes (ADR 17), mas só tem valor depois de existir o envio.

**Teste independente**: enviar mais que o limite com um cliente e conferir o 429, e que outro cliente continua sendo atendido.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um cliente que já enviou o número de arquivos do limite no minuto, **quando** envia mais um, **então** a resposta é 429 em ProblemDetails com `Retry-After` dizendo em quantos segundos tentar de novo.
2. **Dado** esse cliente bloqueado, **quando** outro cliente envia, **então** o outro é atendido normalmente.
3. **Dado** a mesma identidade do cliente em outro minuto, **quando** envia, **então** é atendido de novo.
4. **Dado** o limite alterado na configuração, **quando** a API sobe, **então** o novo valor vale, e um valor zero ou negativo impede a subida nomeando a chave.
5. **Dado** um cliente que só consulta, **quando** consulta, **então** o limite de envios não se aplica.
6. **Dado** um pedido sem token ou sem o escopo de escrita, **quando** chega, **então** a resposta é 401 ou 403 e ele não conta no limite de ninguém.
7. **Dado** um cliente que envia arquivos recusados por erro de conteúdo, **quando** passa do limite, **então** recebe 429 do mesmo jeito: o envio recusado conta.

---

### User Story 6 - Operar e desenvolver com segurança (Priority: P3)

Quem opera configura as chaves de cifra e de busca antes de subir, e a API se recusa a subir sem elas, dizendo qual falta. Quem desenvolve tem três XMLs de exemplo fictícios, válidos e corretos, para testar sem dado real.

**Por que esta prioridade**: sem as chaves o sistema não pode proteger nada, e sem exemplos ninguém consegue testar. Mas nenhum dos dois é o comportamento que o cliente vê.

**Teste independente**: subir a API sem cada chave e ver a recusa; enviar os exemplos e ver o 201.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** que falta a chave de cifra ativa, a lista de chaves ou a chave de busca, **quando** a API sobe, **então** ela termina em até 10 segundos nomeando a chave que falta, sem mostrar valor nenhum.
2. **Dado** uma chave com tamanho errado, ou uma chave ativa que não está na lista, **quando** a API sobe, **então** ela termina nomeando a chave.
3. **Dado** o repositório, **quando** se varre por segredos, **então** nenhuma chave de cifra nem de busca está nele, e os testes geram as suas.
4. **Dado** os três exemplos em `docs/exemplos`, **quando** cada um é enviado, **então** a resposta é 201, e a chave de acesso de cada um tem a composição e o dígito verificador corretos.
5. **Dado** os exemplos, **quando** se examina o conjunto, **então** há pelo menos um com emitente ou participante pessoa física, todos os CPF e CNPJ têm dígito verificador válido, nenhum dado é real, e a NFS-e tem a data de emissão da nota em dia diferente da data da emissão da DPS.
6. **Dado** um banco vazio, **quando** a API sobe, **então** o armazenamento do documento, do conteúdo cifrado e do evento é criado pela migration, e uma segunda subida não altera nada.

---

### Edge Cases

Casos de borda.

- O mesmo documento salvo com outra indentação tem outro conteúdo para efeito de reenvio: responde 409 (ADR 6).
- Dois documentos de tipos diferentes nunca colidem pela chave, porque o modelo está dentro dela e a NFS-e tem 50 posições.
- Chave de acesso com dígito verificador errado, ou que não bate com o emitente, é aceita: o sistema não confere esses dois pontos (ADR 19). A chave de uma NF-e avulsa leva o CNPJ da SEFAZ e é aceita.
- XML sem namespace, ou com o namespace de outro leiaute, responde 422.
- Data de emissão sem fuso, com `Z` ou com fração de segundo responde 422.
- CNPJ com letras minúsculas responde 422. CNPJ alfanumérico em maiúsculas é aceito.
- Valor com três casas decimais, com zero à esquerda ou acima do limite de inteiros do leiaute responde 422.
- UF do emitente `EX` responde 422. UF `EX` num participante é aceita.
- Participante ausente, ou estrangeiro (`idEstrangeiro`, CNPJ só com zeros no CT-e, `NIF` ou `cNaoNIF` na NFS-e), é aceito, e nenhum documento é guardado para ele.
- NFS-e emitida pelo tomador ou pelo intermediário: o emitente guardado continua sendo `emit`.
- Arquivo vazio responde 400. Arquivo que não é XML responde 422.
- Mais de uma parte `file` no mesmo envio responde 400.
- Falha de banco no meio do envio responde 500 sem detalhe interno e não deixa dado parcial.
- Quem tem só o escopo de leitura recebe 403 no envio, e isso não conta no limite.
- O tipo de conteúdo declarado na parte `file` não é conferido: um XML válido enviado como `application/octet-stream` é aceito, e um arquivo que não é XML responde 422 pelo conteúdo.
- A codificação do XML é a que o leitor de XML aceitar. O sistema não acrescenta regra própria sobre ela.
- Token válido sem a claim que identifica o cliente conta numa partição única, compartilhada pelos tokens nessa situação, no limite de envios.
- Um conteúdo cifrado com uma chave que saiu da configuração não pode ser decifrado. Isso só aparece quando alguém decifra, na 003, que define a resposta.
- Falta de uma chave que a feature seguinte usará (como a do evento publicado) não impede nada: nada é publicado aqui.

## Requirements *(mandatory)*

Requisitos. Seção obrigatória.

### Functional Requirements

Requisitos funcionais.

- **FR-001**: A API DEVE aceitar o envio de um arquivo XML em `multipart/form-data`, no campo `file`, de quem tem o escopo de escrita, e responder 401 sem token e 403 sem o escopo (origem: R1, ADR 13)
- **FR-002**: Um documento novo DEVE responder 201 com o cabeçalho `Location` e um corpo com o identificador, o tipo (`Nfe`, `Cte` ou `Nfse`), a chave de acesso e `created` verdadeiro (origem: R1)
- **FR-003**: O `Location` DEVE apontar para a rota de detalhe do documento, que nasce na 003. A 002 confere só o valor do cabeçalho (origem: R1)
- **FR-004**: O sistema DEVE identificar o documento pelo tipo e pela chave de acesso, e o conteúdo pelo SHA-256 dos bytes recebidos (origem: R7, ADR 6)
- **FR-005**: O reenvio do mesmo arquivo DEVE responder 200 com o mesmo identificador e `created` falso, sem gravar nada (origem: R7, ADR 6)
- **FR-006**: Um arquivo de conteúdo diferente com a chave de um documento já gravado DEVE responder 409 e não gravar nada (origem: R7, ADR 6)
- **FR-007**: Envios simultâneos da mesma chave DEVEM deixar um documento e um evento só, e os envios que perdem a disputa DEVEM seguir a regra do reenvio (origem: R7, ADR 6)
- **FR-008**: A gravação do documento, do conteúdo cifrado e do evento DEVE ser atômica: ou os três ficam, ou nenhum (origem: R3, ADR 9)
- **FR-009**: O sistema DEVE ler e validar a NF-e modelo 55 (raiz `nfeProc`), o CT-e modelo 57 (raiz `cteProc`) e a NFS-e do padrão nacional (raiz `NFSe`), nos caminhos e formatos de `docs/arquitetura.md`, seção "Regras fiscais" (origem: R1, ADR 19)
- **FR-010**: O sistema DEVE responder 422 com o motivo para NFC-e (modelo 65), CT-e OS (modelo 67), XML de evento fiscal, outra raiz ou outro namespace (origem: R1, ADR 19)
- **FR-011**: O sistema DEVE responder 422 apontando o campo quando um campo obrigatório faltar ou estiver fora do formato (origem: R1, ADR 19, ADR 16)
- **FR-012**: O sistema DEVE responder 422 para XML mal formado e para XML com DTD ou entidade externa, sem resolver nenhum recurso externo (origem: ADR 19)
- **FR-013**: O sistema DEVE aceitar o CNPJ alfanumérico em letras maiúsculas e o CPF de 11 dígitos, e a data de emissão com fuso, no formato da seção "Formatos comuns" da arquitetura (origem: ADR 19)
- **FR-014**: O segundo participante DEVE ser opcional, e um participante estrangeiro ou sem documento DEVE ser aceito sem guardar documento para ele (origem: ADR 19)
- **FR-015**: O emitente DEVE ser sempre o grupo `emit`, inclusive na NFS-e emitida pelo tomador ou pelo intermediário (origem: ADR 19)
- **FR-016**: O sistema NÃO DEVE conferir os dígitos verificadores, a assinatura, o protocolo, a situação na SEFAZ, a versão do leiaute nem a coerência entre a chave e os campos (origem: ADR 19)
- **FR-017**: O sistema DEVE guardar o instante da emissão em UTC e a data local da emissão, separados, e usar a data local no evento. Na NFS-e, a emissão é a da nota (`dhProc`), não a da DPS (origem: ADR 15, ADR 19)
- **FR-018**: Um arquivo de mais de 1 MiB DEVE responder 413, um envio que não é multipart DEVE responder 415 e um multipart sem o campo `file`, vazio, com mais de um `file` ou com o corpo quebrado DEVE responder 400, todos em ProblemDetails (origem: ADR 16)
- **FR-019**: O XML recebido DEVE ser guardado cifrado, numa estrutura separada dos dados do documento, com a identificação da chave que o cifrou, de modo que decifrado volte idêntico ao arquivo e não decifre se copiado para outro documento (origem: R6, ADR 7)
- **FR-020**: Os dados do documento (tipo, número, série, UF do emitente, valor, datas, estado inicial `Received`) DEVEM ser guardados fora do XML cifrado, em claro (origem: R2)
- **FR-021**: O CPF DEVE existir fora do XML cifrado só como valor de busca e forma mascarada, para o emitente, para o segundo participante e dentro da chave de acesso. A forma mascarada mostra só os seis dígitos do meio, no formato `***.456.789-**`. O CNPJ fica em claro (origem: R6, ADR 8)
- **FR-022**: A chave de acesso DEVE ser mascarada, no que é guardado para exibição e na resposta, nas posições do documento do emitente quando for NF-e ou CT-e com CPF ou `000` nas posições 7 a 9, ou NFS-e com `1` na posição 9. Caso contrário, em claro (origem: R6, ADR 8)
- **FR-023**: O CPF e o CNPJ DEVEM ser normalizados na gravação, retirando a pontuação (pontos, barra e traço), de modo que o mesmo número escrito com ou sem pontuação gere o mesmo valor de busca. A normalização não troca letras: o CNPJ alfanumérico só é aceito com letras maiúsculas (origem: ADR 8)
- **FR-024**: Cada documento gravado DEVE gerar um evento `DocumentReceived` com os cinco campos exatos (identificador do documento, tipo, data local da emissão, UF do emitente e valor), sem nenhum campo que possa trazer dado pessoal (origem: R3, ADR 9, ADR 10)
- **FR-025**: O envio recusado e o reenvio idêntico NÃO DEVEM gerar evento, e nada DEVE ser publicado nesta feature (origem: R3, ADR 9)
- **FR-026**: O sistema DEVE limitar os envios por cliente, identificado pela claim `sub`, a 100 por minuto por padrão, ajustável por configuração, e responder 429 em ProblemDetails com `Retry-After` acima do limite. Só contam os envios de clientes autenticados com o escopo de escrita, e as consultas não têm limite (origem: ADR 17)
- **FR-027**: A API DEVE exigir na subida a chave de cifra ativa, a lista de chaves de cifra e a chave de busca, cada chave com exatamente 32 bytes, nomear a que faltar ou estiver inválida (tamanho errado, ativa fora da lista) sem mostrar valor, e não subir sem elas (origem: R6, ADR 7, ADR 8, ADR 18)
- **FR-028**: Chaves e segredos NÃO DEVEM estar no repositório, e o XML, a chave de acesso, o CPF, o CNPJ, os nomes e as chaves NÃO DEVEM aparecer em log nem em mensagem de erro (origem: R6, constitution III)
- **FR-029**: A migration desta feature DEVE criar o armazenamento do documento, do conteúdo cifrado e do evento a publicar (origem: ADR 4, ADR 9)
- **FR-030**: O repositório DEVE trazer três XMLs de exemplo fictícios, um por tipo, em `docs/exemplos`, com chave de composição e dígito verificador corretos, CPF e CNPJ com dígito verificador válido, ao menos um com pessoa física, e a NFS-e com a data da nota em dia diferente da data da DPS (origem: R5, ADR 19)
- **FR-031**: Os ADRs 6 e 17 DEVEM passar a Aceito no PR desta feature, com o ajuste que a implementação exigir (origem: constitution, fluxo de desenvolvimento)

### Key Entities *(include if feature involves data)*

Entidades principais. Inclua se a feature envolve dados.

- **Documento**: um documento fiscal recebido. Tem tipo, chave de acesso (em claro ou mascarada, e uma forma de busca), número, série, instante e data local da emissão, emitente (documento de busca e forma de exibição, UF), segundo participante opcional, valor, estado `Received`, SHA-256 do arquivo e datas de recebimento.
- **Conteúdo cifrado**: o XML recebido, cifrado, ligado a um único documento, com a identificação da chave que o cifrou.
- **Evento a publicar**: o `DocumentReceived` de um documento, com os cinco campos, gravado junto e ainda não publicado.
- **Participante**: o emitente ou o segundo participante, com CPF ou CNPJ normalizado; o CPF só existe como valor de busca e forma mascarada.
- **Cliente**: quem envia, identificado pela claim `sub` do token, para o limite de envios.

## Success Criteria *(mandatory)*

Critérios de sucesso. Seção obrigatória.

### Measurable Outcomes

Resultados mensuráveis.

- **SC-001**: Os três XMLs de exemplo são aceitos com 201, e o reenvio de cada um responde 200 com o mesmo identificador, em 100% dos casos.
- **SC-002**: Em 20 repetições de 10 envios simultâneos do mesmo arquivo novo, fica sempre um documento e um evento, e nenhum envio recebe erro.
- **SC-003**: Um catálogo de pelo menos 20 arquivos inválidos (um por situação de recusa listada nos cenários e nos casos de borda) recebe o status certo e um motivo em 100% dos casos, sem gravar nada.
- **SC-004**: Depois de enviar os exemplos com pessoa física, uma varredura de tudo o que foi gravado fora do XML cifrado e de todos os logs não encontra nenhum CPF.
- **SC-005**: O conteúdo cifrado de 100% dos documentos gravados, decifrado, é idêntico ao arquivo recebido, byte a byte.
- **SC-006**: 100% dos documentos gravados têm exatamente um evento, com os cinco campos e nenhum a mais, e 0% dos recusados ou reenviados geram evento.
- **SC-007**: O 101º envio de um cliente no mesmo minuto recebe 429 com `Retry-After`, enquanto outro cliente é atendido normalmente.
- **SC-008**: Para cada chave de segurança obrigatória, subir sem ela ou com valor inválido termina a API em até 10 segundos com uma mensagem que a nomeia e não mostra valor.
- **SC-009**: Uma falha injetada no meio da gravação deixa 0 documentos, 0 conteúdos e 0 eventos parciais.

## Assumptions

Premissas.

- O cliente é um sistema com token que tem o escopo de escrita. A emissão do token e os escopos vêm da 001.
- Quem tem o escopo de escrita pode descobrir, pelas respostas 200 e 409, que um documento já existe. É um risco aceito: o escopo é de sistemas autorizados a enviar.
- A API envia um arquivo por vez. Mais de um campo `file` no mesmo envio é erro de pedido mal formado.
- Contam no limite os envios de clientes autenticados com o escopo de escrita, inclusive os recusados por erro de conteúdo. O limite é por instância da API (ADR 17).
- Documento excluído e a regra "reenviar documento excluído responde 409" nascem com a exclusão, na 003. Nesta feature nenhum documento é excluído.
- A perda das chaves de cifra torna ilegíveis os XMLs gravados com elas, e o backup das chaves é de quem opera. O README avisa.
- Rotacionar chaves e recifrar conteúdos antigos ficam fora do escopo (ADR 7). Só a chave ativa cifra os documentos novos, e cada conteúdo guarda qual chave o cifrou.
- A listagem, o detalhe, o download, a alteração e a exclusão são da 003. A publicação do evento, o Worker e o resumo diário são da 004. Não há validação por XSD, assinatura nem consulta à SEFAZ.
- O estado inicial do documento é `Received`. A mudança de estado é da 003.
- Os valores de tempo e de volume dos critérios são o ponto de partida, e o plano pode ajustá-los com justificativa.
- Os testes geram as próprias chaves e usam um banco e um broker próprios (001, FR-016).
- Dependência: a 001 entrega a autenticação, o formato de erro, a configuração validada na subida e o ambiente de testes. Os ADRs 6 e 17, propostos, são ratificados nesta feature.
