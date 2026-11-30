# Especificação da feature: Gerenciamento de documentos

**Branch da feature**: `003-gerenciamento`

**Criada em**: 2026-11-30

**Status**: Rascunho

**Entrada**: descrição do usuário: "Consulta e manutenção dos documentos recebidos na 002. Quem tem o escopo de leitura lista os documentos com filtros e paginação e vê o detalhe com o CPF mascarado, quem tem o escopo do XML baixa o XML original idêntico ao enviado, quem tem o escopo de escrita altera o status, e quem tem o escopo de exclusão exclui sem apagar o registro. Alteração e exclusão usam concorrência otimista, e um documento excluído responde 410 e não é restaurado por novo envio."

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

- Q: Os filtros por CPF ou CNPJ são separados por papel (emitente e segundo participante) ou um só que acha o número em qualquer papel? → A: Separados. Um filtro procura só o emitente e outro só o segundo participante, e dois filtros juntos se combinam com "e". Quem busca o que um cliente emitiu não quer o que ele recebeu, e o par HMAC de cada papel já existe separado no banco.
- Q: O CPF, o CNPJ e a chave de acesso podem ir como parâmetro de URL na lista? → A: Sim. A arquitetura fixa `GET /api/documents` com filtros. A API não registra a consulta em log nem devolve o valor, e o risco de proxies ou navegadores guardarem a URL fica registrado como aceito.

## User Scenarios & Testing *(mandatory)*

Cenários de usuário e testes. Seção obrigatória.

### User Story 1 - Listar documentos com filtros e paginação (Priority: P1)

Quem consulta, com o escopo de leitura, lista os documentos recebidos, página a página, e estreita a lista por tipo, UF do emitente, período da emissão, CPF ou CNPJ do emitente ou do segundo participante e chave de acesso. A lista mostra só o que não é sigiloso: o CPF e a chave que contém CPF aparecem mascarados.

**Por que esta prioridade**: o enunciado pede listar com paginação e filtros (R4). Sem a lista, quem opera não encontra o que foi enviado, e a busca por CPF ou CNPJ é o filtro que o dia a dia de um escritório de contabilidade mais usa.

**Teste independente**: gravar documentos de vários tipos, UFs, datas e participantes (inclusive pessoa física), listar sem filtro e com cada filtro, e conferir quais documentos voltam, a ordem, as páginas e que nenhum CPF sai inteiro.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** documentos gravados, **quando** quem tem `documents:read` lista sem filtro, **então** recebe a primeira página, do mais recente para o mais antigo pela emissão, com o total de itens e de páginas.
2. **Dado** documentos de tipos e UFs diferentes, **quando** o filtro de tipo ou de UF do emitente é informado, **então** só voltam os que combinam, e filtros juntos se combinam com "e".
3. **Dado** um documento emitido às 22h30 de 10/05 com fuso `-03:00`, **quando** o período pedido é 10/05 a 10/05, **então** ele volta, porque o filtro olha a data local da emissão, e o período 11/05 a 11/05 não o traz.
4. **Dado** um emitente pessoa física, **quando** se filtra pelo CPF dele, com ou sem pontuação, **então** os documentos dele voltam, e a lista mostra o CPF mascarado (`***.456.789-**`).
5. **Dado** uma chave de acesso que contém CPF, **quando** se filtra por essa chave inteira, **então** o documento volta, com a chave mascarada na resposta.
6. **Dado** um pedido com parâmetro fora do formato, **quando** chega, **então** a resposta é 400 com o motivo por parâmetro, e nada é consultado.
7. **Dado** um documento excluído, **quando** a lista é pedida, **então** ele não aparece.

---

### User Story 2 - Ver o detalhe de um documento (Priority: P1)

Quem tem o escopo de leitura abre um documento pelo identificador e vê os dados fiscais extraídos, com o CPF e a chave mascarados quando for o caso, e uma identificação da versão para alterar depois com segurança.

**Por que esta prioridade**: o enunciado pede consultar o detalhe de um documento (R4), e a versão que ele devolve é a base de toda alteração concorrente.

**Teste independente**: abrir um documento de cada tipo, um inexistente, um excluído e um de pessoa física.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um documento existente, **quando** quem tem `documents:read` o abre, **então** a resposta é 200 com os dados fiscais, o status, as datas de recebimento e de alteração, e a identificação da versão no cabeçalho `ETag`.
2. **Dado** um documento de pessoa física, **quando** o detalhe é aberto, **então** o CPF e a chave aparecem mascarados, como na lista.
3. **Dado** um identificador que não existe, **quando** o detalhe é pedido, **então** a resposta é 404.
4. **Dado** um documento excluído, **quando** o detalhe é pedido, **então** a resposta é 410.

---

### User Story 3 - Baixar o XML original (Priority: P2)

Quem tem o escopo do XML baixa o arquivo exatamente como foi enviado, decifrado na hora. É o único caminho em que o CPF inteiro sai do sistema.

**Por que esta prioridade**: quem emite ou audita precisa do XML original, que a lei manda guardar. Fica depois da lista e do detalhe porque depende de um documento já encontrado, e fica separado em um escopo próprio justamente por expor dado pessoal.

**Teste independente**: enviar os exemplos, baixar cada um e comparar byte a byte com o enviado; tentar sem o escopo, de um inexistente e de um excluído.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um documento gravado, **quando** quem tem `documents:xml` pede o XML, **então** a resposta é 200 `application/xml`, o arquivo se chama `<id>.xml` e os bytes são idênticos aos enviados.
2. **Dado** um token com `documents:read` mas sem `documents:xml`, **quando** pede o XML, **então** a resposta é 403, e nada é decifrado.
3. **Dado** um documento inexistente ou excluído, **quando** o XML é pedido, **então** a resposta é 404 ou 410, respectivamente.
4. **Dado** um documento cifrado com uma chave que saiu da configuração, **quando** o XML é pedido, **então** a resposta é 500 sem detalhe interno, e o log registra o identificador do documento e a chave faltante, sem o conteúdo.

---

### User Story 4 - Alterar o status com concorrência segura (Priority: P2)

Quem tem o escopo de escrita marca um documento como revisado. Os dados fiscais nunca mudam; só o status interno muda, e só do estado recebido para o revisado. Dois pedidos que partem da mesma versão não se sobrescrevem: um vence e o outro é avisado.

**Por que esta prioridade**: o enunciado pede atualizar um documento (R4). A decisão de não alterar dados fiscais protege a validade do documento autorizado (ADR 14), e a versão evita perder uma alteração sem perceber.

**Teste independente**: alterar com a versão certa, com a versão antiga, sem a versão, com transição inválida, e dois pedidos simultâneos da mesma versão.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um documento recebido e a versão lida no detalhe, **quando** o status é alterado para revisado informando essa versão, **então** a resposta é 200 com o documento atualizado e uma nova versão no cabeçalho `ETag`, e a data de alteração é gravada.
2. **Dado** um pedido de alteração sem o cabeçalho de versão, **quando** chega, **então** a resposta é 428 e nada muda.
3. **Dado** uma versão que já não é a atual, **quando** a alteração chega, **então** a resposta é 412 e nada muda.
4. **Dado** um documento já revisado, **quando** se pede o mesmo status ou outro, **então** a resposta é 422, porque só há uma transição.
5. **Dado** dois pedidos simultâneos com a mesma versão, **quando** os dois chegam, **então** um tem sucesso e o outro recebe 412, e o documento fica com uma só alteração.
6. **Dado** um corpo que traz qualquer campo além do status, ou ilegível, **quando** chega, **então** a resposta é 400, e os dados fiscais continuam intactos.
7. **Dado** um documento excluído, **quando** a alteração chega, **então** a resposta é 410, mesmo com versão antiga.

---

### User Story 5 - Excluir sem apagar o registro (Priority: P2)

Quem tem o escopo de exclusão exclui um documento. A linha e o XML ficam guardados pelo prazo legal, mas o documento some da lista e do detalhe, e reenviar o mesmo arquivo não o traz de volta.

**Por que esta prioridade**: o enunciado pede excluir documentos (R4). Apagar de fato quebraria a guarda do XML e o resumo diário, que já somou o documento (ADR 14).

**Teste independente**: excluir, repetir a exclusão, listar, abrir o detalhe, baixar o XML, reenviar o arquivo, e excluir concorrendo com uma alteração.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um documento existente, **quando** quem tem `documents:delete` o exclui, **então** a resposta é 204, a data da exclusão é gravada e a linha e o XML cifrado continuam guardados.
2. **Dado** um documento já excluído, **quando** a exclusão é repetida, **então** a resposta é 204 de novo.
3. **Dado** um documento inexistente, **quando** a exclusão é pedida, **então** a resposta é 404.
4. **Dado** um documento excluído, **quando** o mesmo XML é reenviado, **então** a resposta é 409 e o documento continua excluído.
5. **Dado** uma versão informada que já não é a atual, **quando** a exclusão chega, **então** a resposta é 412. Sem versão informada, a exclusão vale para o documento como estiver.
6. **Dado** uma alteração que leu a versão de antes da exclusão, **quando** ela chega depois da exclusão, **então** a resposta é 412 ou 410, e o documento continua excluído.
7. **Dado** uma exclusão e uma alteração simultâneas, **quando** as duas chegam, **então** o resultado é sempre consistente: o documento fica excluído, e a alteração ou foi aplicada antes ou recebeu 412 ou 410.

---

### User Story 6 - Cada operação exige o escopo certo e não vaza dado pessoal (Priority: P2)

Cada operação da feature só responde a quem tem o escopo dela, e nada do que é sigiloso aparece onde não deve: nem em respostas de lista e detalhe, nem em mensagens de erro, nem em log.

**Por que esta prioridade**: o enunciado pede boas práticas com dados sensíveis (R6). Esta feature é a que mais expõe dados pessoais, então a prova de que nada vaza é parte do que ela entrega.

**Teste independente**: chamar cada operação sem token, com um escopo errado e com o escopo certo; varrer respostas e logs de um fluxo completo atrás do CPF e do CNPJ dos exemplos.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** cada operação, **quando** chega sem token, **então** a resposta é 401, e com token sem o escopo da operação, 403.
2. **Dado** um fluxo completo (listar, detalhar, baixar, alterar, excluir, erros), **quando** os logs e as respostas são capturados, **então** nenhum CPF inteiro, chave de acesso inteira de CPF, nome, chave de cifra ou valor de filtro aparece em log nem em mensagem de erro, exceto o XML baixado por quem tem o escopo do XML.
3. **Dado** um filtro por CPF, **quando** a consulta é feita, **então** o CPF informado não é gravado em log nem devolvido no corpo da resposta.

---

### Edge Cases

Casos de borda.

- O período com data inicial maior que a final responde 400, e um período com só uma das pontas é aceito.
- Uma página além da última responde 200 com a lista vazia e os totais corretos.
- O mesmo CPF ou CNPJ com e sem pontuação acha os mesmos documentos. CNPJ alfanumérico só vale em maiúsculas, como na gravação.
- Um filtro por CPF ou CNPJ procura só valores completos e exatos. Parte de um número não acha nada.
- O filtro por chave de acesso usa a chave inteira, sem o prefixo `NFe`, `CTe` ou `NFS`, e acha o documento mesmo quando a chave guardada está mascarada.
- O mesmo número em papéis diferentes vale para cada filtro no seu papel: um documento que tem o CNPJ X como emitente não aparece no filtro de segundo participante pelo CNPJ X.
- Um documento sem segundo participante (estrangeiro ou ausente) nunca aparece no filtro por segundo participante.
- Duas alterações com a mesma versão e um reenvio do mesmo arquivo ao mesmo tempo mantêm tudo consistente: o reenvio não altera o documento.
- Um identificador que não é um identificador válido responde 404, como um que não existe.
- A exclusão não muda o status do documento, e a alteração de um documento excluído nunca tem efeito.

## Requirements *(mandatory)*

Requisitos. Seção obrigatória.

### Functional Requirements

Requisitos funcionais.

- **FR-001**: A API DEVE listar os documentos para quem tem o escopo de leitura, paginados, do mais recente para o mais antigo pela emissão (desempate estável pelo identificador), sem os excluídos, e responder 401 sem token e 403 sem o escopo (origem: R4, ADR 13)
- **FR-002**: A lista DEVE aceitar os filtros tipo, UF do emitente, período de emissão (data inicial e final, inclusivas), CPF ou CNPJ do emitente, CPF ou CNPJ do segundo participante e chave de acesso, cada um separado dos demais e todos combinados com "e"; o filtro do emitente nunca acha o segundo participante, nem o contrário (origem: R4, ADR 8)
- **FR-003**: O filtro de período DEVE usar a data local da emissão, sem conversão de fuso, e aceitar datas no formato `AAAA-MM-DD` (origem: ADR 15)
- **FR-004**: Os filtros por CPF, CNPJ e chave DEVEM achar o documento pelo valor completo e exato, normalizado como na gravação, sem que o banco guarde o CPF nem a chave com CPF em claro (origem: ADR 8, R6)
- **FR-005**: A resposta da lista DEVE trazer a página pedida, o tamanho, o total de itens e o total de páginas; o tamanho da página tem padrão e máximo, o número da página vai de 1 a 1.000.000, e fora do limite responde 400 (origem: R4, ADR 16)
- **FR-006**: Parâmetro de consulta fora do formato (tipo desconhecido, UF fora das 27, data inválida, período invertido, CPF ou CNPJ mal formado, chave mal formada, página ou tamanho fora do limite) DEVE responder 400 com o motivo por parâmetro, sem citar o valor (origem: ADR 16, R6)
- **FR-007**: A lista e o detalhe DEVEM mostrar o CPF do emitente e do segundo participante mascarados (`***.456.789-**`), o CNPJ em claro, e a chave de acesso mascarada nas posições do CPF quando ela contém CPF (origem: ADR 8, R6)
- **FR-008**: O detalhe DEVE responder 200 com os dados fiscais extraídos, o status, as datas de recebimento e de alteração, e a versão do documento no cabeçalho `ETag`; inexistente responde 404 e excluído responde 410 (origem: R4, ADR 14)
- **FR-009**: O XML DEVE ser baixado só por quem tem o escopo do XML, em `application/xml`, com o arquivo `<id>.xml`, decifrado na hora e idêntico byte a byte ao enviado; inexistente responde 404 e excluído responde 410 (origem: R6, ADR 7, ADR 8, ADR 13)
- **FR-010**: Se a chave que cifrou o XML já não está na configuração, o download DEVE responder 500 sem detalhe interno, registrando em log só o identificador do documento e o identificador da chave faltante (origem: ADR 7, ADR 16)
- **FR-011**: O status DEVE ser alterado só por quem tem o escopo de escrita, com uma única transição, de `Received` para `Reviewed`, validada no domínio; qualquer outra transição, inclusive repetir o status atual, responde 422 (origem: R4, ADR 14)
- **FR-012**: O pedido de alteração DEVE aceitar só o campo de status; qualquer outro campo ou um corpo ilegível responde 400, e os dados fiscais do documento nunca mudam depois de gravados (origem: ADR 14)
- **FR-013**: A alteração DEVE exigir a versão do documento no cabeçalho `If-Match`: ausente responde 428, versão que já não é a atual responde 412, e a versão nova volta no `ETag` da resposta 200 (origem: ADR 14)
- **FR-014**: Dois pedidos de alteração partindo da mesma versão DEVEM resultar em um sucesso e um 412, em todas as repetições de um teste de concorrência (origem: ADR 14, arquitetura: Concorrência e integridade)
- **FR-015**: A exclusão DEVE ser feita só por quem tem o escopo de exclusão, gravar a data da exclusão sem apagar a linha nem o XML cifrado, e responder 204, inclusive quando o documento já estava excluído; inexistente responde 404 (origem: R4, ADR 14)
- **FR-016**: A exclusão DEVE aceitar a versão em `If-Match` como opcional: com ela, versão que já não é a atual responde 412; sem ela, a exclusão vale para o documento como estiver e não altera o status (origem: ADR 14)
- **FR-017**: Uma alteração que leu a versão de antes da exclusão DEVE receber 412 ou 410 e não ter efeito, e a exclusão e a alteração simultâneas DEVEM deixar o documento excluído e consistente em todas as repetições de um teste de concorrência (origem: ADR 14, arquitetura: Concorrência e integridade)
- **FR-018**: Reenviar o XML de um documento excluído, com qualquer conteúdo, DEVE responder 409 e manter o documento excluído, cumprindo a linha do ADR 6 que a 002 deixou para esta feature (origem: ADR 6, ADR 14)
- **FR-019**: A data de alteração e a data de exclusão DEVEM ser guardadas em claro, a versão DEVE mudar a cada alteração, e a exclusão e o status DEVEM aparecer no detalhe (origem: ADR 14)
- **FR-020**: Todas as respostas de erro desta feature DEVEM seguir o formato único em ProblemDetails, com o campo `code` estável, e nunca trazer XML, CPF, CNPJ, chave de acesso, nome nem o valor de um filtro (origem: ADR 16, R6)
- **FR-021**: O CPF e a chave de acesso inteiros DEVEM sair do sistema só no download do XML, e nenhum log DEVE registrar XML, chave de acesso, CPF, CNPJ, nome, chave de cifra nem valor de filtro, só identificadores, o caso de uso, a duração e o `sub` (origem: R6, arquitetura: Segurança)
- **FR-022**: Cada operação DEVE declarar e exigir o escopo dela: leitura para listar e detalhar, XML para baixar, escrita para alterar e exclusão para excluir (origem: ADR 13)
- **FR-023**: O `Location` do 201 da 002 DEVE passar a apontar para um detalhe que responde 200 para o documento recém-criado (origem: arquitetura: Contrato público)
- **FR-024**: As consultas NÃO DEVEM ter limite de envios por cliente (origem: ADR 17)
- **FR-025**: A documentação da API (OpenAPI e README com exemplos de requisição e resposta) DEVE cobrir as cinco operações novas, os filtros, o `ETag` e o `If-Match` (origem: R9)
- **FR-026**: As respostas do download do XML NÃO DEVEM ser guardadas em cache por navegadores nem intermediários, e as de lista e detalhe DEVEM poder ser guardadas só em cache privado (origem: R6)
- **FR-027**: Cada download de XML, alteração e exclusão DEVE registrar em log o identificador do documento, o caso de uso e o `sub` de quem pediu, para quem opera saber quem acessou o CPF inteiro, sem registrar o conteúdo (origem: R6, FR-021)

### Key Entities *(include if feature involves data)*

Entidades principais. Inclua se a feature envolve dados.

- **Documento**: o documento fiscal da 002, agora com data de alteração, data de exclusão (nula enquanto não excluído) e versão. Os dados fiscais não mudam.
- **Versão**: a identificação do estado do documento no momento da leitura, devolvida no detalhe e na alteração, usada para detectar alteração concorrente.
- **Página de documentos**: o resultado da lista, com os itens, a página, o tamanho e os totais.
- **Consulta**: o conjunto de filtros e a paginação de um pedido de lista.
- **Cliente**: quem chama, identificado pela claim `sub` do token, usada só em log.

## Success Criteria *(mandatory)*

Critérios de sucesso. Seção obrigatória.

### Measurable Outcomes

Resultados mensuráveis.

- **SC-001**: Cada filtro da lista, sozinho e combinado, devolve exatamente os documentos esperados num conjunto de pelo menos 30 documentos de três tipos, várias UFs, datas e participantes, em 100% dos casos testados.
- **SC-002**: Em todos os documentos de exemplo com pessoa física, nenhum CPF inteiro aparece na lista, no detalhe, em mensagem de erro ou em log, e o CPF inteiro aparece só no XML baixado.
- **SC-003**: O XML baixado é idêntico byte a byte ao enviado nos três exemplos e em um arquivo de 1 MiB, em 100% dos casos.
- **SC-004**: Em 20 repetições de dois pedidos simultâneos de alteração da mesma versão, um tem sucesso e o outro recebe 412, sempre.
- **SC-005**: Em 20 repetições de uma alteração e uma exclusão simultâneas, o documento termina excluído e consistente, e a alteração ou foi aplicada antes ou recebeu 412 ou 410.
- **SC-006**: Um documento excluído não aparece na lista, responde 410 no detalhe, no XML e na alteração, e reenviar o mesmo arquivo responde 409, em 100% dos casos.
- **SC-007**: Cada uma das cinco operações responde 401 sem token e 403 sem o escopo, e nunca grava nem decifra nada nesses casos.
- **SC-008**: A lista de um banco com 100 mil documentos responde dentro dos limites de desempenho de `docs/arquitetura.md`, medidos na 005.

## Assumptions

Premissas.

- Os escopos e a validação do token vêm da 001. Os quatro escopos já existem, e esta feature só os usa.
- A ordem da lista é fixa: emissão do mais recente para o mais antigo, com desempate pelo identificador. Ordenação escolhida por quem consulta fica fora do escopo.
- O tamanho de página padrão é 20 e o máximo é 100. Um valor fora disso responde 400.
- Os filtros por CPF, CNPJ e chave vão como parâmetros da URL da lista. Proxies e navegadores podem guardar a URL, e esse risco é aceito: a API não registra a consulta nem devolve o valor, e o filtro exige o escopo de leitura.
- As consultas não têm limite de uso por cliente (ADR 17). O risco de uma consulta cara repetida é aceito: a lista tem tamanho máximo, número de página limitado e índices nos filtros.
- Os filtros por CPF, CNPJ e chave são de igualdade exata. Busca parcial não existe, porque o banco só guarda o valor de busca (ADR 8).
- Filtrar por status e por valor não faz parte desta feature.
- A única transição de status é `Received` para `Reviewed`. Repetir o status atual responde 422, e a idempotência da repetição vem da versão (ADR 14).
- A exclusão não restaura nada e não é desfeita. O resumo diário continua contando o documento excluído (ADR 11).
- Quem tem o escopo de exclusão sabe pelo 204 e pelo 404 se um documento existe, e quem tem o escopo de leitura sabe pelo 200, 404 e 410 se um documento existe ou foi excluído. É um risco aceito, como o da 002.
- A perda da chave que cifrou um XML torna o download daquele documento impossível, e isso responde 500. O backup das chaves é de quem opera (README da 002).
- O resumo diário, o Worker e a publicação do evento são da 004. O teste de carga e os limites de desempenho são da 005.
- Não há alteração de dados fiscais, correção de documento nem carta de correção: um XML corrigido é outro documento.
