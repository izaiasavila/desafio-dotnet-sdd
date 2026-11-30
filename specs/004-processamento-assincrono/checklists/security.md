# Checklist de segurança e confiabilidade: Processamento assíncrono dos documentos

**Objetivo**: avaliar se os requisitos de segurança, de proteção de dados pessoais e de confiabilidade do processamento assíncrono estão completos, claros, consistentes e verificáveis, para a revisão do PR
**Criado em**: 2026-11-30
**Feature**: [spec.md](../spec.md)

**Nota**: este checklist é gerado pelo comando `/speckit-checklist` a partir do contexto e dos requisitos da feature.
**Responsável pela revisão**: este checklist é um artefato de revisão da qualidade dos requisitos e pertence a quem revisa. Marque um item com `[x]` só quando quem revisa concluir que o critério de qualidade do requisito foi atendido.
**Significado da marcação**: `[x]` quer dizer que o critério foi revisado e atendido quanto à qualidade do requisito. Não quer dizer que a implementação está concluída.

**Escopo**: dado pessoal em mensagens, filas e logs, rejeição sem o corpo, configuração e segredos, saúde, reprocessamento, idempotência e concorrência, entrega pelo menos uma vez e falhas, consulta do resumo e escopo. **Profundidade**: padrão. **Público**: revisão do PR.

## Dado pessoal em mensagens e filas

- [ ] CHK001 Os cinco campos do evento e a rejeição de qualquer campo a mais ou faltando estão definidos de forma que se possa verificar objetivamente? [Measurability, Spec §FR-001, FR-016]
- [ ] CHK002 Está definido o que acontece com os cabeçalhos que uma mensagem traz de fora quando ela é copiada para uma espera ou para a fila de erro? [Gap, Spec §FR-014]
  - _Achado do agente: lacuna real. A cópia de uma mensagem válida repetia "os headers originais", e um cabeçalho de fora poderia carregar um dado pessoal. FR-014 e o contrato de mensageria passaram a copiar só os cabeçalhos conhecidos e a descartar o resto._
- [ ] CHK003 A regra de copiar o identificador e o tipo só se estiverem no formato esperado vale para toda cópia (espera, erro e rejeitadas), e não só para a rejeitada? [Consistency, Spec §FR-017]
  - _Achado do agente: FR-017 falava só da rejeitada. Passou a valer para qualquer cópia._
  - _Revisão externa (Codex): o formato livre (`^[A-Za-z0-9-]{1,64}$` e `^[A-Za-z]{1,40}$`) aceitava os dígitos de um CPF e um nome próprio. FR-017 passou a copiar só um GUID e só `DocumentReceived`._
- [ ] CHK004 O motivo da rejeição é um código de uma lista fechada, sem nome de campo nem valor, mesmo quando o campo a mais vem de fora? [Clarity, Spec §FR-016]
  - _Achado do agente: a pesquisa dizia "o nome do campo, quando útil", e o nome de um campo a mais também vem de fora. Retirado: só o código._
- [ ] CHK005 O tamanho máximo do corpo de uma mensagem está definido nos requisitos, e não só no plano? [Gap, Spec §FR-016]
  - _Achado do agente: o limite de 4 KiB só estava na pesquisa. FR-016 passou a citá-lo._
- [ ] CHK006 Está definido, para cada tipo de fila (resumo, espera, erro, rejeitadas), o que pode e o que não pode estar nela, e isso é mensurável? [Coverage, Spec §FR-025, SC-008]

## Logs, configuração e segredos

- [ ] CHK007 O que pode aparecer em log (identificador, contador, código do motivo, duração) está definido, e não só o que não pode? [Clarity, Spec §FR-025]
- [ ] CHK008 A URI de conexão com o broker, que traz usuário e senha, está entre o que nunca vai a log nem a mensagem de erro? [Gap, Spec §FR-025]
  - _Achado do agente: lacuna real. FR-025 passou a listar a URI de conexão._
- [ ] CHK009 A mensagem de configuração inválida cita a chave e a regra, nunca o valor, e fica claro que a falta do broker na subida não é configuração inválida? [Clarity, Spec §FR-023]
- [ ] CHK010 Está definido de onde vêm as credenciais do broker fora do desenvolvimento, e que a credencial padrão do `appsettings.Development.json` vale só para o contêiner descartável? [Completeness, Plan §Contrato de configuração]
- [ ] CHK011 O Worker não usar as chaves de cifra nem de busca está registrado como requisito, e não só como consequência do desenho? [Assumption, Plan §Contrato de configuração]

## Saúde, reprocessamento e operação

- [ ] CHK012 Está definido que a saúde do Worker não revela detalhe, e o risco de uma porta anônima está registrado? [Assumption, Spec §FR-022]
- [ ] CHK013 O reprocessamento por modo de execução do Worker, e não por endpoint, está justificado, e está dito quem pode executá-lo? [Assumption, Spec §FR-018, Clarifications]
- [ ] CHK014 O reprocessamento mexe só nas mensagens válidas que esgotaram as tentativas, e as rejeitadas ficam onde estão? [Clarity, Spec §FR-018]
- [ ] CHK015 O comportamento do reprocessamento interrompido no meio está definido? [Coverage, Spec §FR-019]
- [ ] CHK016 O risco de as filas de erro e de rejeitadas crescerem sem limite está registrado como aceito? [Assumption, Spec §Assumptions]
  - _Achado do agente: lacuna real. Acrescentada premissa de risco aceito, com o painel do broker como acompanhamento._
- [ ] CHK017 Está registrado quem pode publicar no broker, e que a validação do contrato não substitui o controle de acesso a ele? [Assumption, Spec §Assumptions]
  - _Achado do agente: lacuna real. Acrescentada premissa de acesso ao broker restrito a quem opera._

## Idempotência e concorrência

- [ ] CHK018 A unicidade pelo documento, e não pela mensagem, está definida de modo que dois eventos de identificadores diferentes do mesmo documento somem uma vez? [Clarity, Spec §FR-008, Edge Cases]
- [ ] CHK019 Está definido que o registro do documento como somado e a soma acontecem juntos, e que a confirmação ao broker vem depois? [Completeness, Spec §FR-007]
- [ ] CHK020 O requisito de dois Workers publicando sem repetir o mesmo evento é mensurável, com número de repetições? [Measurability, Spec §FR-003, SC-002]
- [ ] CHK021 O requisito de eventos simultâneos do mesmo dia sem perder soma é mensurável, com número de repetições? [Measurability, Spec §FR-009, SC-004]
- [ ] CHK022 A inbox nunca ser limpa e a retenção do outbox serem independentes está dito, para a idempotência valer depois de o evento ser apagado? [Consistency, Spec §FR-008, Edge Cases]
- [ ] CHK023 Dois Workers apagando os mesmos eventos enviados têm resultado definido? [Gap, Spec §FR-004]
  - _Achado do agente: lacuna real. FR-004 passou a dizer que o segundo não falha._
- [ ] CHK024 Está definido que o resumo nunca diminui, e que o total do dia comporta qualquer volume que a API aceite? [Completeness, Spec §FR-010]

## Entrega pelo menos uma vez e falhas

- [ ] CHK025 Está definido o que acontece quando o Worker cai entre a confirmação do broker e a marcação do evento, e entre a confirmação da cópia e a da original? [Coverage, Spec §FR-003, FR-015]
- [ ] CHK026 Um evento que o broker confirma mas não encaminha a nenhuma fila fica pendente, e isso está dito nos requisitos? [Completeness, Spec §FR-002]
- [ ] CHK027 O número de tentativas antes da fila de erro está definido sem ambiguidade a partir do número de esperas? [Ambiguity, Spec §FR-013]
  - _Achado do agente: a spec dizia "esgotadas as esperas" sem dizer quantas tentativas isso dá. FR-013 passou a dizer: uma mais uma por espera, quatro com o padrão._
- [ ] CHK028 A regra de só o consumo repetir, e não o acesso ao banco, é consistente com as esperas do consumo? [Consistency, Spec §FR-020, FR-013]
- [ ] CHK029 Os requisitos de reconexão cobrem a subida sem o broker e a queda depois de conectado, com um prazo mensurável? [Measurability, Spec §FR-021, SC-005]
- [ ] CHK030 Está definido o que acontece com a mensagem que espera quando os tempos de espera mudam na configuração? [Gap, Spec §Edge Cases]
  - _Achado do agente: lacuna real. Acrescentado ao caso de borda; o plano resolve pondo o tempo no nome da fila._
- [ ] CHK031 Os tempos do endereço de pronto (3 segundos do banco e 5 segundos no total) são consistentes entre a spec e o ADR 20? [Consistency, Spec §FR-022, SC-009]

## Consulta do resumo, escopo e independência da API

- [ ] CHK032 O escopo da consulta do resumo, o 400 sem citar o valor e o 401 e o 403 estão definidos? [Completeness, Spec §FR-012]
- [ ] CHK033 O resumo não traz dado pessoal, e isso é uma propriedade verificável do que se grava? [Measurability, Spec §FR-006, Key Entities]
- [ ] CHK034 A independência da API do broker e do Worker é um requisito verificável, e não só uma intenção? [Measurability, Spec §FR-005]
- [ ] CHK035 O requisito de a API e o Worker aplicarem cada migration uma vez, subindo juntos, é mensurável? [Measurability, Spec §FR-024]

## Achados da revisão externa

- [ ] CHK036 Está definido o destino de uma mensagem que estoura o limite de entregas do broker, para ela não ser descartada depois de quedas repetidas? [Gap, Spec §FR-030]
  - _Revisão externa (Codex): lacuna real. Só as esperas tinham dead-letter. FR-030 manda a mensagem para a fila de erro e tira o limite das filas de erro e de rejeitadas._
- [ ] CHK037 O valor do resumo tem um limite que cabe exato em todas as camadas (banco, soma, leitura e JSON)? [Gap, Spec §FR-010]
  - _Revisão externa (Codex): lacuna real. `numeric(38,2)` não cabe no `decimal` do .NET. FR-010 fixa 26 inteiros e 2 decimais._

## Notas

- Marque um item com `[x]` só depois que a revisão confirmar que o critério de qualidade do requisito foi atendido
- Deixe desmarcados os itens que ainda pedem esclarecimento, correção ou avaliação de quem revisa
- O `/speckit-implement` lê o estado das caixas como um gate e não pode alterar as marcações
- `checklists/requirements.md` tem um ciclo de vida próprio, mantido pelo `/speckit-specify` e pelo `/speckit-clarify`
- Registre comentários e achados junto do item
- Os itens são numerados em sequência para facilitar a referência
