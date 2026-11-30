# Especificação da feature: Fundação

**Branch da feature**: `001-fundacao`

**Criada em**: 2026-11-30

**Status**: Rascunho

**Entrada**: descrição do usuário: "001-fundacao. A API sobe, autentica, autoriza por escopo, responde erros num formato único e tem testes e CI, ainda sem regra de negócio de documentos fiscais."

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

- Q: Quais itens de configuração a API deve exigir na subida já na 001? → A: Banco e autenticação (conexão com o banco; emissor e audiência do token e, fora de desenvolvimento, a autoridade). As chaves de cifra e de HMAC passam a ser exigidas na 002, quando forem usadas.
- Q: Como a rastreabilidade trata os FR que não dá para provar com um teste NUnit, como a regra da `main` e as instruções de rodar com ou sem Docker? → A: Verificação executável por script. O script de rastreabilidade aceita um terceiro tipo de evidência, um comando de verificação declarado, que consulta a regra da `main` pela API do GitHub ou confere que o passo a passo existe e cita os comandos. A constitution ganha esse tipo de evidência por emenda, no PR desta feature.
- Q: Quais statuses de erro a 001 deve provar em formato único, se vários só passam a ser gerados por features posteriores? → A: O mapeamento inteiro. A 001 prova que cada tipo de erro do mapeamento vira o status certo, com endpoints de prova que existem só nos testes. As features seguintes herdam o mapeamento e só acrescentam quem gera o erro. O limitador de envios nasce na 002; a 001 entrega o formato do 429.
- Q: A 001 também deve provar os erros 413 (arquivo grande demais) e 415 (tipo de conteúdo não aceito) no formato único? → A: Não. O FR-006 vale para todo erro que passa pelo pipeline, mas a 001 prova só os tipos do mapeamento. A 002, que cria o envio de arquivo, prova o 413 e o 415 com o endpoint real.

## User Scenarios & Testing *(mandatory)*

Cenários de usuário e testes. Seção obrigatória.

### User Story 1 - Acesso controlado e erros previsíveis (Priority: P1)

Quem integra com a API é um sistema cliente que apresenta um token. A API só atende em `/api` quem apresenta um token válido com o escopo que o endpoint exige. Toda recusa e todo erro tratado pela API chegam num formato único, com um identificador para rastrear o caso.

**Por que esta prioridade**: sem controle de acesso e sem formato de erro, nenhuma das features seguintes pode expor um endpoint com segurança nem ser testada de forma consistente. É a base de todas.

**Teste independente**: com um endpoint de prova em `/api` que exige um escopo, chamar sem token, com token inválido, com token sem o escopo e com token correto, e conferir o status e o corpo de cada resposta.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um endpoint de `/api` que exige um escopo, **quando** a chamada vem sem token, **então** a resposta é 401 no formato único de erro, com identificador de rastreio.
2. **Dado** um token expirado, emitido por outro emissor ou para outra audiência, **quando** a chamada chega, **então** a resposta é 401 no formato único.
3. **Dado** um token válido sem o escopo exigido, **quando** a chamada chega, **então** a resposta é 403 no formato único.
4. **Dado** um token válido com o escopo exigido, **quando** a chamada chega, **então** a API atende.
5. **Dado** um token cujos escopos vêm como um texto separado por espaço, e outro cujos escopos vêm como várias entradas, **quando** cada um chama um endpoint que exige um desses escopos, **então** os dois são atendidos.
6. **Dado** um endpoint de prova que produz cada tipo de erro esperado (pedido mal formado, não encontrado, excluído, conflito, versão antiga, conteúdo não aceito, precondição ausente e limite de envios excedido), **quando** ele é chamado, **então** a resposta traz o status do mapeamento (400, 404, 410, 409, 412, 422, 428 e 429) no formato único.
7. **Dado** uma falha inesperada no atendimento, **quando** a resposta é enviada, **então** o status é 500 no formato único, com o identificador de rastreio e sem nenhum detalhe interno.
8. **Dado** um endpoint de `/api` registrado sem declarar o escopo que exige, **quando** os testes rodam, **então** um teste falha apontando o endpoint.

---

### User Story 2 - Operar a instalação com segurança (Priority: P2)

Quem opera a instalação sobe a API, configura e observa se ela está viva e pronta. A API se recusa a subir com configuração errada, diz qual item está errado e prepara o banco sozinha, mesmo quando mais de um processo sobe ao mesmo tempo.

**Por que esta prioridade**: operar sem saber se a API está pronta, ou descobrir um erro de configuração só na primeira chamada, custa horas. Vem logo depois do acesso controlado.

**Teste independente**: subir a API com cada item de configuração obrigatório faltando ou inválido e conferir que ela não sobe e nomeia o item; subir com a configuração correta e conferir as duas respostas de saúde, com o banco disponível e indisponível.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** uma configuração obrigatória ausente ou com valor inválido, **quando** a API sobe, **então** ela termina com uma mensagem que nomeia o item e não atende nenhuma chamada.
2. **Dado** a API rodando, **quando** se consulta a verificação de vida, **então** a resposta é 200 sem depender do banco.
3. **Dado** o banco disponível, **quando** se consulta a verificação de prontidão, **então** a resposta é 200.
4. **Dado** o banco indisponível, **quando** se consulta a verificação de prontidão, **então** a resposta é 503, e a verificação de vida continua 200.
5. **Dado** um banco vazio, **quando** a API sobe, **então** o banco fica na versão mais recente do seu esquema.
6. **Dado** dois processos subindo ao mesmo tempo contra o mesmo banco, **quando** ambos terminam de subir, **então** cada alteração do esquema foi aplicada uma vez só e nenhum dos dois falhou.
7. **Dado** a API rodando, **quando** se consulta qualquer verificação de saúde, **então** a resposta não exige token e não revela detalhe interno.

---

### User Story 3 - Documentação navegável da API (Priority: P2)

Quem integra navega pela descrição da API e experimenta chamadas em ambiente de desenvolvimento.

**Por que esta prioridade**: o enunciado pede documentação mínima da API (R9). Ela nasce vazia de endpoints de negócio, mas o mecanismo e a regra de onde ela aparece ficam prontos para as features seguintes.

**Teste independente**: subir a API em desenvolvimento e em outro ambiente, e conferir onde a descrição e a tela de navegação respondem.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** a API em desenvolvimento, **quando** se abre a descrição da API, **então** ela responde sem token e lista os endpoints existentes.
2. **Dado** a API em desenvolvimento, **quando** se abre a tela de navegação, **então** ela responde sem token.
3. **Dado** a API fora do ambiente de desenvolvimento, **quando** se tenta abrir a descrição ou a tela de navegação, **então** elas não existem.

---

### User Story 4 - Desenvolver e testar localmente, com ou sem Docker (Priority: P2)

Quem desenvolve roda a API e a suíte de testes na própria máquina, usando Docker para o banco e o broker de mensagens ou, se preferir, instalações locais deles. Existem testes de unidade, de integração e de arquitetura.

**Por que esta prioridade**: o enunciado exige testes (R5, O2) e instruções para rodar localmente sem Docker obrigatório (E1). As features seguintes dependem desse ambiente para provar o que entregam.

**Teste independente**: em duas máquinas, uma com Docker e outra com banco e broker instalados, seguir só o passo a passo e rodar a API e todos os testes.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** uma máquina com Docker, **quando** quem desenvolve segue o passo a passo, **então** o banco e o broker sobem e a API roda.
2. **Dado** uma máquina sem Docker, com banco e broker instalados, **quando** quem desenvolve segue o passo a passo, **então** a API roda.
3. **Dado** qualquer um dos dois ambientes, **quando** se rodam os testes, **então** os de unidade, de integração e de arquitetura executam e passam, sem dados nem chaves do ambiente de uso real.
4. **Dado** que um projeto passe a referenciar outro contra a regra de camadas, **quando** os testes rodam, **então** o teste de arquitetura falha.
5. **Dado** um projeto da Application que passe a usar a biblioteca de web, de banco ou de mensageria, **quando** os testes rodam, **então** o teste de arquitetura falha.

---

### User Story 5 - Integração contínua que protege a main (Priority: P3)

Quem abre um PR recebe, sem ação manual, a verificação de build sem avisos, testes, formatação, vulnerabilidades, rastreabilidade de requisitos, versões fixadas e licenças. A main só aceita mudança com essa verificação aprovada.

**Por que esta prioridade**: a constitution exige evidência real e o CI verde. Entra por último porque depende de haver código e testes para verificar, mas precisa existir antes da 002.

**Teste independente**: abrir um PR com um aviso de build, outro com um teste falhando, outro com um FR sem teste e outro com um pacote de licença não aprovada, e conferir que cada um é recusado pela verificação.

**Acceptance Scenarios** (cenários de aceite):

1. **Dado** um PR que introduz um aviso de build, **quando** a verificação roda, **então** ela falha.
2. **Dado** um PR com código fora do padrão de formatação, **quando** a verificação roda, **então** ela falha.
3. **Dado** um PR que traz uma dependência com vulnerabilidade conhecida, **quando** a verificação roda, **então** ela falha.
4. **Dado** uma spec com um FR sem teste que o cubra, **quando** a verificação roda, **então** ela falha apontando o FR.
5. **Dado** um pacote com licença fora da lista aprovada, ou uma versão não fixada, **quando** os testes rodam, **então** um teste falha.
6. **Dado** a verificação aprovada, **quando** se tenta fazer merge, **então** a main aceita; **dado** a verificação ausente ou reprovada, **então** a main recusa.

---

### Edge Cases

Casos de borda.

- Token com assinatura inválida ou malformado: 401 no formato único, nunca 500.
- Token válido com escopo parecido com o exigido (por exemplo, um prefixo ou sufixo a mais): conta como sem o escopo, 403.
- A verificação de prontidão com o banco lento: responde 503 dentro de um tempo limite, em vez de ficar pendurada.
- Falha na aplicação do esquema do banco na subida: a API não sobe e diz o motivo, sem deixar o esquema pela metade.
- Configuração do banco ausente, ou do token incompleta (sem emissor ou audiência, ou, fora de desenvolvimento, sem autoridade): a API não sobe e nomeia o item (ADR 18).
- Rejeições feitas pelo servidor antes de a requisição chegar à aplicação, como linha de requisição malformada ou cabeçalhos grandes demais, ficam fora da garantia do formato único de erro (ADR 16).
- Mensagens de erro e logs desta feature não trazem token, senha nem chave.

## Requirements *(mandatory)*

Requisitos. Seção obrigatória.

### Functional Requirements

Requisitos funcionais.

- **FR-001**: A API DEVE exigir token válido em todo endpoint de `/api` e responder 401 quando o token faltar, estiver expirado, tiver assinatura inválida ou tiver emissor ou audiência diferentes dos configurados (origem: ADR 13)
- **FR-002**: A API DEVE responder 403 quando o token for válido mas não trouxer o escopo que o endpoint exige (origem: ADR 13)
- **FR-003**: A API DEVE aceitar os escopos do token tanto como um texto separado por espaço quanto como várias entradas (origem: ADR 13)
- **FR-004**: A autorização DEVE negar por padrão: um endpoint sem política declarada exige ao menos autenticação, e os endpoints de `/api` declaram o escopo que exigem (origem: ADR 13, R6)
- **FR-005**: Os testes DEVEM falhar se algum endpoint registrado em `/api` não declarar o escopo que exige (origem: ADR 13, R6)
- **FR-006**: Toda resposta de erro que passa pelo pipeline da API DEVE usar o formato único de problema, com identificador de rastreio, inclusive 400, 401, 403, 404, 409, 410, 412, 413, 415, 422, 428, 429 e 500. Esta feature prova 400, 401, 403, 404, 409, 410, 412, 422, 428, 429 e 500; o 413 e o 415 são provados na 002, que cria o envio de arquivo (origem: ADR 16)
- **FR-007**: A resposta 500 NÃO DEVE conter detalhe interno da falha (origem: ADR 16, R6)
- **FR-008**: Cada tipo de erro esperado dos casos de uso (pedido mal formado, não encontrado, excluído, conflito, versão antiga, conteúdo não aceito, precondição ausente e limite de envios excedido) DEVE corresponder a um único status HTTP, traduzido num só lugar, e a feature DEVE provar o mapeamento inteiro (origem: ADR 5, ADR 16)
- **FR-009**: A API DEVE oferecer uma verificação de vida, que responde 200 enquanto o processo roda, e uma de prontidão, que responde 200 com o banco disponível e 503 sem ele, ambas sem token e sem detalhe interno (origem: ADR 20)
- **FR-010**: A verificação de prontidão DEVE responder dentro de um tempo limite quando o banco não responde (origem: ADR 20)
- **FR-011**: A API DEVE publicar a descrição dos seus endpoints e uma tela para navegar por eles, sem exigir token, só no ambiente de desenvolvimento (origem: R9)
- **FR-012**: A API DEVE validar na subida a configuração do banco e a do token (emissor, audiência e, fora de desenvolvimento, autoridade) e, quando um item faltar ou for inválido, terminar nomeando o item, sem atender chamadas (origem: ADR 18)
- **FR-013**: Segredos DEVEM ficar fora do repositório e fora de mensagens de erro e de log (origem: ADR 18, R6)
- **FR-014**: A API DEVE aplicar as alterações pendentes do esquema do banco na subida, e dois processos subindo ao mesmo tempo DEVEM aplicar cada alteração uma só vez, sem falha (origem: ADR 4)
- **FR-015**: Quem desenvolve DEVE poder subir o banco e o broker com Docker ou usar instalações locais, e rodar a API e os testes nos dois casos, com instruções simples (origem: E1)
- **FR-016**: Os testes DEVEM gerar suas próprias chaves e tokens e usar um banco e um broker próprios, sem tocar dados de uso real (origem: R5, R6)
- **FR-017**: A solução DEVE ter testes de unidade e de integração (origem: R5)
- **FR-018**: A solução DEVE ter testes de arquitetura que verifiquem as referências entre projetos e as bibliotecas proibidas em cada camada, conforme `docs/arquitetura.md` (origem: O2, ADR 3)
- **FR-019**: A integração contínua DEVE rodar, em todo PR, build sem avisos, testes, verificação de formatação, auditoria de vulnerabilidades e verificação de rastreabilidade (origem: ADR 21)
- **FR-020**: A verificação de rastreabilidade DEVE falhar quando um FR de qualquer spec não tiver evidência, com identificador `NNN/FR-xxx`. Aceita como evidência um teste automatizado, um marcador no script de carga ou um comando de verificação declarado, para o que não cabe num teste, como a regra da `main` (origem: constitution, princípio II)
- **FR-021**: As versões das dependências e do SDK DEVEM ser fixadas, e um teste DEVE falhar quando um pacote tiver licença fora da lista aprovada (origem: ADR 21)
- **FR-022**: A lista de pacotes, versões e licenças DEVE ficar num documento do repositório, junto das ferramentas externas, e o teste de licenças DEVE compará-la com a solução (origem: ADR 21)
- **FR-023**: A main DEVE exigir a verificação de integração contínua aprovada para aceitar mudanças (origem: constitution, princípio VII)

### Key Entities *(include if feature involves data)*

Entidades principais. Inclua se a feature envolve dados.

- **Token de acesso**: credencial apresentada pelo cliente, com emissor, audiência, validade e escopos.
- **Escopo**: permissão nomeada que um endpoint exige. Os quatro do sistema são leitura, escrita, exclusão e download do XML (ADR 13).
- **Erro de resposta**: corpo único de problema, com status, título, identificador de rastreio e, quando for o caso, os erros por campo.
- **Configuração**: ajustes de ambiente validados na subida. Nesta feature, o banco e o token. Os demais entram nas features que os usam.
- **Versão do esquema do banco**: o ponto em que o banco está, avançado na subida.

## Success Criteria *(mandatory)*

Critérios de sucesso. Seção obrigatória.

### Measurable Outcomes

Resultados mensuráveis.

- **SC-001**: 100% das chamadas a `/api` sem token ou com token inválido recebem 401, e 100% das chamadas com token sem o escopo recebem 403, ambas no formato único de erro.
- **SC-002**: Nenhum endpoint de `/api` é aceito sem declarar o escopo: a suíte falha em 100% dos casos em que isso acontece.
- **SC-003**: Em 100% dos testes de erro, o corpo traz o identificador de rastreio, e nenhuma resposta 500 traz detalhe interno.
- **SC-004**: Com o banco indisponível, a prontidão responde 503 em até 5 segundos, e a vida continua respondendo 200.
- **SC-005**: Para cada item obrigatório de configuração desta feature (banco e token), subir sem ele ou com valor inválido termina a API em até 10 segundos com uma mensagem que nomeia o item.
- **SC-006**: Com dois processos subindo juntos contra um banco vazio, em 20 repetições, o esquema fica na versão mais recente todas as vezes e nenhum processo falha.
- **SC-007**: Quem desenvolve consegue rodar a API e a suíte inteira em até 15 minutos a partir de um clone, seguindo só as instruções, com Docker ou sem ele.
- **SC-008**: A suíte inteira, incluindo os testes de integração, termina em até 5 minutos numa máquina de desenvolvimento.
- **SC-009**: Cada um dos cinco defeitos plantados num PR de teste (aviso de build, formatação, vulnerabilidade, FR sem teste e licença não aprovada) é recusado pela integração contínua.
- **SC-010**: Um PR com a verificação reprovada ou ausente não pode ser mesclado na main.

## Assumptions

Premissas.

- A feature não traz endpoint de negócio. Para provar a autenticação, a autorização e o formato de erro, os testes registram endpoints de prova que existem só neles.
- O emissor dos tokens é externo: em desenvolvimento, as ferramentas do próprio SDK; fora dele, um provedor de identidade configurado (ADR 13).
- O Worker não nasce aqui. A API não fala com o broker (docs/arquitetura.md), mas o ambiente local e os testes de integração já oferecem o broker, porque as features 002 a 005 dependem dele.
- O banco nasce sem tabelas de negócio. O mecanismo de aplicar o esquema na subida é provado com uma alteração de esquema vazia ou de prova.
- A exigência da integração contínua na main é ligada depois que o job de CI rodar uma vez no PR da própria 001 e antes do merge, com a aprovação da pessoa. A verificação do FR-023 roda no CI e só passa depois disso, então a primeira execução falha só nela.
- Valores concretos de tempo limite, como os 5 e os 10 segundos dos critérios, são o ponto de partida e o plano pode ajustá-los com justificativa.
- Fora do escopo desta feature: regras de negócio de documentos fiscais, o Worker, o resumo, o teste de carga e o README final.
- A constitution, princípio II, hoje lista só teste NUnit e script de carga como evidência. A emenda que acrescenta o comando de verificação entra no PR desta feature, com versão MINOR e relatório de impacto.
- O 413 e o 415 nascem do envio de arquivo, que é da 002. A 001 não os prova.
- O limitador de envios é da 002 (ADR 17). Esta feature só garante que a resposta 429, quando existir, sai no formato único.
- Dependência: o ADR 5 (resultado dos casos de uso), o 18 (configuração) e o 20 (health checks, parte da API) estão propostos e são ratificados no PR desta feature.
