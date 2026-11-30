# Checklist de segurança: Gerenciamento de documentos

**Objetivo**: avaliar se os requisitos de segurança e de proteção de dados pessoais do gerenciamento estão completos, claros, consistentes e verificáveis, para a revisão do PR
**Criado em**: 2026-11-30
**Feature**: [spec.md](../spec.md)

**Nota**: este checklist é gerado pelo comando `/speckit-checklist` a partir do contexto e dos requisitos da feature.
**Responsável pela revisão**: este checklist é um artefato de revisão da qualidade dos requisitos e pertence a quem revisa. Marque um item com `[x]` só quando quem revisa concluir que o critério de qualidade do requisito foi atendido.
**Significado da marcação**: `[x]` quer dizer que o critério foi revisado e atendido quanto à qualidade do requisito. Não quer dizer que a implementação está concluída.

**Escopo**: escopo por operação, CPF e chave mascarados, filtros por valor de busca e CPF na URL, download do XML decifrado, concorrência otimista, exclusão sem apagar e reenvio, erros e logs. **Profundidade**: padrão. **Público**: revisão do PR.

## Escopo por operação

- [ ] CHK001 Cada uma das cinco operações tem o escopo exigido escrito, e a regra "sem token 401, sem escopo 403" vale para todas? [Completeness, Spec §FR-001, FR-009, FR-011, FR-015, FR-022]
- [ ] CHK002 Está definido que a verificação do escopo vem antes de qualquer leitura, decifração ou gravação? [Clarity, Spec §US6, SC-007]
- [ ] CHK003 A relação entre os escopos está definida: `documents:xml` sozinho dá acesso a outras operações, ou cada escopo vale só para a sua? [Ambiguity, Spec §FR-022]
- [ ] CHK004 O risco de quem tem um escopo descobrir se um documento existe (200, 204, 404, 410) está registrado como aceito para os escopos de leitura e de exclusão? [Assumption, Spec §Assumptions]
  - _Achado do agente: só o escopo de leitura estava registrado. Acrescentado o de exclusão (204 e 404) às premissas._

## CPF e chave mascarados

- [ ] CHK005 A forma mascarada do CPF e a da chave estão definidas para a lista e para o detalhe, sem depender de ler outro documento? [Clarity, Spec §FR-007]
- [ ] CHK006 A regra de mascarar a chave é a mesma da 002 e do ADR 8, e a spec a referencia em vez de redefini-la? [Consistency, Spec §FR-007]
- [ ] CHK007 Todos os campos de resposta que podem conter CPF estão enumerados (emitente, segundo participante, chave, erros)? [Coverage, Spec §FR-007, FR-020]
- [ ] CHK008 O CPF inteiro sair só no download do XML é um requisito verificável e não conflita com nenhuma resposta de erro ou de log? [Measurability, Spec §FR-021, SC-002]

## Filtros e CPF na URL

- [ ] CHK009 O comportamento do filtro por CPF e CNPJ está definido quando o valor tem pontuação, letras minúsculas ou tamanho errado? [Edge Case, Spec §FR-004, FR-006]
- [ ] CHK010 A busca exata, sem busca parcial, está justificada pelo que o banco guarda, e a spec diz que não existe outra? [Assumption, Spec §Assumptions]
- [ ] CHK011 O risco de o CPF ficar na URL (proxy, histórico do navegador) está registrado como aceito, com a contrapartida de a API não registrar nem devolver o valor? [Assumption, Spec §Clarifications, Assumptions]
- [ ] CHK012 Está definido que o valor do filtro nunca aparece na mensagem de erro 400, nem no log, nem na resposta? [Completeness, Spec §FR-006, FR-020, FR-021]
- [ ] CHK013 O filtro do emitente e o do segundo participante são separados sem ambiguidade, e o resultado de um nunca acha o outro? [Clarity, Spec §FR-002]
- [ ] CHK014 O limite do número da página e do tamanho está definido, para um pedido absurdo não custar caro nem estourar? [Gap, Spec §FR-005]
  - _Achado do agente: faltava limite para o número da página. FR-005 passou a dizer de 1 a 1.000.000, e o contrato e o modelo de dados acompanham._
- [ ] CHK015 O risco de consultas caras repetidas, já que consulta não tem limite de uso, está registrado como aceito? [Assumption, Spec §FR-024, Assumptions]
  - _Achado do agente: o ADR 17 isenta a consulta, mas a spec não registrava o risco. Acrescentado às premissas._

## Download do XML

- [ ] CHK016 O requisito de o XML baixado ser idêntico ao enviado é mensurável, com o tamanho máximo incluído? [Measurability, Spec §FR-009, SC-003]
- [ ] CHK017 Está definido o que acontece quando a chave que cifrou o XML não está na configuração ou o conteúdo não decifra, e o que vai para o log? [Edge Case, Spec §FR-010]
- [ ] CHK018 O nome do arquivo baixado não carrega CPF nem chave? [Clarity, Spec §FR-009]
- [ ] CHK019 Existe requisito sobre cache da resposta que traz o XML inteiro e a que traz dados mascarados? [Gap, Spec §FR-026]
  - _Achado do agente: lacuna real. Acrescentado FR-026 (download sem cache; lista e detalhe só em cache privado) e o cabeçalho no contrato._
- [ ] CHK020 Existe requisito de registrar quem baixou o XML, que é o único caminho do CPF inteiro? [Gap, Spec §FR-027]
  - _Achado do agente: lacuna real. Acrescentado FR-027 (identificador do documento, caso de uso e `sub` em log, sem conteúdo)._

## Concorrência otimista

- [ ] CHK021 O formato aceito do `If-Match` e o que acontece com `*`, valor fraco ou ilegível estão definidos? [Ambiguity, Spec §FR-013]
- [ ] CHK022 A ordem das verificações do `PATCH` (corpo, `If-Match`, existência, exclusão, versão, transição) está definida e é a mesma na spec, no contrato e na arquitetura? [Consistency, Spec §FR-013, Contract §PATCH]
- [ ] CHK023 Os dois casos de concorrência (`PATCH` com `PATCH`, `PATCH` com `DELETE`) têm resultado mensurável e número de repetições? [Measurability, Spec §FR-014, FR-017, SC-004, SC-005]
- [ ] CHK024 A versão aparece só no cabeçalho, nunca no corpo, e não revela dado do documento? [Clarity, Spec §Key Entities]

## Exclusão sem apagar e reenvio

- [ ] CHK025 Está definido que a exclusão não altera o status nem os dados fiscais, e que o XML cifrado continua guardado? [Clarity, Spec §FR-015, FR-016]
- [ ] CHK026 O reenvio de um documento excluído, com qualquer conteúdo, responde 409 e isso é consistente com o ADR 6 e com a 002? [Consistency, Spec §FR-018]
- [ ] CHK027 A exclusão repetida (204) e a exclusão concorrente com uma alteração têm resultado definido? [Coverage, Spec §FR-015, FR-017]
- [ ] CHK028 O que significa "sem apagar" está definido contra a retenção legal do XML, e a spec diz que não há exclusão definitiva? [Assumption, Spec §Assumptions]

## Erros e logs

- [ ] CHK029 O formato de erro e os códigos estáveis estão definidos para todos os erros desta feature? [Completeness, Spec §FR-020, Contract]
- [ ] CHK030 "Nenhum log registra XML, chave, CPF, CNPJ, nome ou valor de filtro" cobre todos os níveis, inclusive o log de início de requisição que traz a query string? [Completeness, Spec §FR-021, Plan §Descobertas]
- [ ] CHK031 O que pode aparecer em log (identificador, caso de uso, duração, `sub`) está definido, e não só o que não pode? [Clarity, Spec §FR-021, FR-027]
- [ ] CHK032 O 500 do download sem a chave de cifra diz o que fica fora da resposta e o que vai para o log? [Edge Case, Spec §FR-010]

## Notas

- Marque um item com `[x]` só depois que a revisão confirmar que o critério de qualidade do requisito foi atendido
- Deixe desmarcados os itens que ainda pedem esclarecimento, correção ou avaliação de quem revisa
- O `/speckit-implement` lê o estado das caixas como um gate e não pode alterar as marcações
- `checklists/requirements.md` tem um ciclo de vida próprio, mantido pelo `/speckit-specify` e pelo `/speckit-clarify`
- Registre comentários e achados junto do item
- Os itens são numerados em sequência para facilitar a referência
