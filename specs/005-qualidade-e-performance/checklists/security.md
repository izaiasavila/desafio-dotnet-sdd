# Checklist de segurança e confiabilidade: Qualidade e performance

**Objetivo**: avaliar se os requisitos de segurança e de confiabilidade da medição estão completos, claros, consistentes e verificáveis, para a revisão do PR
**Criado em**: 2026-11-30
**Feature**: [spec.md](../spec.md)

**Nota**: este checklist é gerado pelo comando `/speckit-checklist` a partir do contexto e dos requisitos da feature.
**Responsável pela revisão**: este checklist é um artefato de revisão da qualidade dos requisitos e pertence a quem revisa. Marque um item com `[x]` só quando quem revisa concluir que o critério de qualidade do requisito foi atendido.
**Significado da marcação**: `[x]` quer dizer que o critério foi revisado e atendido quanto à qualidade do requisito. Não quer dizer que a implementação está concluída.

**Escopo**: segredos da carga, vazamento na evidência, massa fictícia, isolamento do ambiente, contratos de erro, portas do Compose, limite de envios, prova de integridade, critério de erro e limites, matriz e licenças. **Profundidade**: padrão. **Público**: revisão do PR.

## Segredos e evidência

- [ ] CHK001 Os segredos da carga estão enumerados (chave de assinatura, chaves de cifra e de busca, tokens) com onde podem e não podem aparecer? [Completeness, Spec §FR-009]
- [ ] CHK002 "Gerados para a execução" define o que acontece com eles no fim, inclusive quando a carga é interrompida? [Gap, Spec §FR-009, Edge Cases]
- [ ] CHK003 Os requisitos dizem por quais meios um segredo pode ficar visível na máquina (variável de ambiente, lista de processos, inspeção do contêiner) e que isso é aceito? [Assumption, Spec §Assumptions]
  - _Achado do agente: lacuna real. Acrescentada premissa na spec: o escopo é a máquina de desenvolvimento._
- [ ] CHK004 A lista do que a evidência não pode conter cobre nome de usuário, nome da máquina, token, chave e dado pessoal, e é a mesma em FR-010 e em SC-007? [Consistency, Spec §FR-010, SC-007]
  - _Achado do agente: FR-010 e SC-007 não citavam o nome da máquina nem o token. Os dois passaram a citar._
- [ ] CHK005 Existe um critério objetivo para a ausência de vazamento na evidência (uma varredura com resultado definido), e não só a intenção? [Measurability, Spec §SC-007]
- [ ] CHK006 A descrição da máquina tem os campos definidos (processador, memória, sistema, versões), de modo que não precise incluir nada que identifique quem roda? [Clarity, Spec §FR-010]

## Massa e isolamento

- [ ] CHK007 "Fictícia" para a massa exclui dado de pessoa ou empresa real de forma explícita? [Clarity, Spec §FR-004]
  - _Achado do agente: a spec dizia só "fictícia". Passou a dizer "sem nenhum dado de pessoa ou empresa real"._
- [ ] CHK008 A reprodutibilidade da massa (mesma semente, mesma massa) é mensurável? [Measurability, Spec §FR-004, Edge Cases]
- [ ] CHK009 O isolamento do ambiente de carga diz o que ele nunca toca (banco, filas e vhost de desenvolvimento) e o que acontece se o ambiente recriado já existir? [Completeness, Spec §FR-008]
- [ ] CHK010 O requisito de que a massa não deixa evento pendente é verificável por um critério objetivo? [Measurability, Spec §FR-004]
- [ ] CHK011 A premissa de que a massa não passa pelo Worker é coerente com o requisito de que o resumo só confere os envios da carga? [Consistency, Spec §Assumptions, FR-011]

## Contratos de erro e exposição

- [ ] CHK012 O 415 diz o que acontece com o corpo (não é lido) e com o que já foi gravado (nada)? [Completeness, Spec §FR-014]
  - _Achado do agente: faltava "sem ler o corpo". Acrescentado em FR-014._
- [ ] CHK013 Os tipos de mídia que dão 415 e os que seguem o fluxo (com `boundary` e `charset`, em qualquer caixa) estão listados sem sobreposição? [Clarity, Spec §FR-014, Edge Cases]
- [ ] CHK014 O 400 de parâmetro desconhecido diz o que a resposta não pode conter (nome e valor), e por quê? [Clarity, Spec §FR-016]
- [ ] CHK015 A posição do 400 e do 415 entre 401, 403, 429 e a validação dos valores está definida? [Gap, Spec §FR-014, FR-016]
- [ ] CHK016 A regra do 400 diz o que vale para parâmetro repetido e para os endpoints sem consulta, em vez de deixar os dois por conta de cada um? [Coverage, Spec §Edge Cases]
- [ ] CHK017 O OpenAPI do envio lista as respostas e os cabeçalhos que o contrato da 002 promete, sem divergência? [Consistency, Spec §FR-015]
- [ ] CHK018 A exposição das portas do Compose está definida para o PostgreSQL, o RabbitMQ e o painel do RabbitMQ, e diz que as portas seguem configuráveis? [Completeness, Spec §FR-020]

## Limite de envios e carga

- [ ] CHK019 "Abaixo do limite de envios" está quantificado, inclusive na virada da janela fixa? [Clarity, Spec §FR-006, Edge Cases]
- [ ] CHK020 Está definido o que a carga faz se o limite de envios for atingido apesar do ritmo (um 429 conta como erro)? [Coverage, Spec §Clarifications]
- [ ] CHK021 A regra de que cada usuário fica na mesma API é coerente com o limite por instância do ADR 17? [Consistency, Spec §FR-005, Assumptions]
- [ ] CHK022 "Erro" está definido para cada cenário (status esperado, conexão e tempo esgotado), e o mesmo critério vale para os cinco? [Clarity, Spec §FR-002, Clarifications]
- [ ] CHK023 Os limites do p95 estão no requisito ou apontam para a arquitetura, sem duas versões dos números? [Consistency, Spec §FR-002]
- [ ] CHK024 Está definido o que fazer quando a máquina é mais lenta que a de referência, sem permitir mudar um limite sem decisão registrada? [Edge Case, Spec §Edge Cases]

## Integridade, matriz e licenças

- [ ] CHK025 A prova de integridade define a igualdade exata (contagem e valor em centavos) e a origem de cada lado da comparação? [Measurability, Spec §FR-011]
- [ ] CHK026 Os 2 minutos de espera têm início e fim definidos, e há o que fazer se o resumo nunca chegar a bater? [Clarity, Spec §FR-011, FR-013]
- [ ] CHK027 O que a verificação de integridade confere fora do resumo (outbox, filas de erro e de rejeitadas) está dito com o critério de zero? [Completeness, Spec §FR-012]
- [ ] CHK028 Um envio repetido pela própria carga (200 em vez de 201) está tratado na comparação? [Edge Case, Spec §Edge Cases]
- [ ] CHK029 A matriz é determinística (sem data, sem máquina, em ordem fixa), de forma que a conferência não falhe por diferença de ambiente? [Clarity, Spec §FR-022, FR-023]
- [ ] CHK030 O requisito de que a matriz saia das marcações já usadas pela constitution não cria uma segunda fonte para o mesmo dado? [Consistency, Spec §FR-022]
- [ ] CHK031 A exceção da licença AGPL do k6 está escrita (processo separado, não distribuído) e limitada às ferramentas fora dos pacotes? [Assumption, Spec §FR-024, Assumptions]
  - _Achado do agente: lacuna real. Acrescentada premissa na spec._
- [ ] CHK032 A auditoria das dependências diz o que conta como falha (vulnerabilidade conhecida, licença fora da lista, divergência com `docs/dependencias.md`) e o que fica na evidência? [Measurability, Spec §FR-024, FR-025]

## Notas

- Marque um item com `[x]` só depois que a revisão confirmar que o critério de qualidade do requisito foi atendido
- Deixe desmarcados os itens que ainda pedem esclarecimento, correção ou avaliação de quem revisa
- O `/speckit-implement` lê o estado das caixas como um gate e não pode alterar as marcações
- `checklists/requirements.md` tem um ciclo de vida próprio, mantido pelo `/speckit-specify` e pelo `/speckit-clarify`
- Registre comentários e achados junto do item
- Os itens são numerados em sequência para facilitar a referência
