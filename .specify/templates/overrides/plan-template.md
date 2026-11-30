# Plano de implementação: [FEATURE]

**Branch**: `[###-feature-name]` | **Data**: [DATA] | **Spec**: [link]

**Entrada**: especificação da feature em `/specs/[###-feature-name]/spec.md`

**Nota**: este template é preenchido pelo comando `/speckit-plan`; a definição do comando descreve o fluxo de execução.

<!--
  Idioma: escreva tudo em português do Brasil.

  Os títulos de seção em inglês (Technical Context, Constitution Check, Complexity Tracking)
  ficam como estão, com a tradução na linha de baixo. A skill /speckit-plan e o
  /speckit-analyze localizam as seções por esses nomes. Também ficam em inglês os termos
  "NEEDS CLARIFICATION", "Phase 0" e "Phase 1", que a skill usa.

  LEIA ANTES DE PLANEJAR, nesta ordem:
  1. docs/arquitetura.md: forma final do sistema (camadas, modelo de dados, endpoints,
     contrato do evento, segurança, regras fiscais, NFRs). O plano detalha só a fatia
     desta feature e aponta para lá em vez de repetir.
  2. .specify/memory/constitution.md: regras que valem sempre.
  3. ROADMAP.md: lugar desta feature na ordem, dependências e requisitos que ela cobre.
  4. Os ADRs de docs/adr/ citados em docs/arquitetura.md ou na spec para esta fatia.

  Fontes: só os arquivos acima e a spec. Não consulte outros repositórios nem
  docs/estudo-de-caso/, que é registro do estudo de caso e não entrada de feature.

  Se a feature exigir uma decisão que contradiz docs/arquitetura.md, ou que não está lá,
  não decida em silêncio: registre na seção "Descobertas" e proponha um ADR novo.

  data-model.md e contracts/ cobrem só a fatia desta feature e apontam para
  docs/arquitetura.md no que já estiver definido lá.
-->

## Resumo

[Extraia da spec: requisito principal + abordagem técnica vinda da pesquisa]

## Referências lidas

<!--
  Liste o que foi lido antes de planejar e a seção usada de cada arquivo.
  Remova a linha de ADR se nenhum se aplica.
-->

- `docs/arquitetura.md`: [seções que valem para esta fatia]
- `.specify/memory/constitution.md`: [versão lida]
- `ROADMAP.md`: [feature, dependências e itens do enunciado cobertos]
- `docs/adr/`: [ADRs citados, ex.: ADR 3]

## Technical Context

Contexto técnico.

<!--
  A stack abaixo é fixa e vem de docs/arquitetura.md, que é a fonte.
  Não troque nenhum item aqui. Se a feature precisar de outra tecnologia ou outra versão,
  isso é uma descoberta: registre em "Descobertas" e proponha um ADR.
  Preencha só os campos marcados entre colchetes, com o que vale para esta feature.
  Marque o que não se sabe como NEEDS CLARIFICATION.
-->

Fonte: `docs/arquitetura.md`, seção "Stack". Copie de lá os itens que esta feature usa, com as
versões. Não liste item que a feature não usa.

**Linguagem/versão**: [de docs/arquitetura.md, seção Stack]

**Dependências principais**: [de docs/arquitetura.md, só as que esta feature usa]

**Armazenamento**: [de docs/arquitetura.md, ou N/A]

**Mensageria**: [de docs/arquitetura.md, ou N/A]

**Testes**: [de docs/arquitetura.md, seção Testes: quais projetos de teste esta feature toca]

**Plataforma alvo**: [conforme docs/arquitetura.md]

**Tipo de projeto**: web-service (API + worker consumidor)

**Metas de desempenho**: [específicas da feature, ex.: p95 da listagem, ou NEEDS CLARIFICATION]

**Restrições**: [específicas da feature, ex.: dado pessoal fora de log e evento, ou NEEDS CLARIFICATION]

**Escala/escopo**: [específicos da feature, ex.: volume de documentos por envio, ou NEEDS CLARIFICATION]

## Constitution Check

Verificação da constitution.

*GATE: precisa passar antes da pesquisa da Phase 0. Reavalie depois do design da Phase 1.*

<!--
  Uma linha por princípio vigente em .specify/memory/constitution.md, na ordem e com o
  nome usado lá. Não resuma nem junte princípios.
  Status: "Passa" ou "Exceção". Toda exceção tem uma linha em Complexity Tracking.
  Exceção sem justificativa é ERROR e bloqueia o plano.
-->

| Princípio | Como esta feature cumpre | Status |
|-----------|--------------------------|--------|
| [Listar cada princípio vigente na constitution, ex.: "I. Especificação primeiro"] | [evidência no plano] | [Passa / Exceção] |

## Descobertas

<!--
  Decisões que esta feature exige e que contradizem docs/arquitetura.md ou não estão lá.
  Cada linha propõe um ADR novo em docs/adr/. O ADR e a atualização de docs/arquitetura.md
  são feitos antes de implementar, com aprovação da pessoa.
  Se não há descoberta, escreva "Nenhuma" e remova a tabela.
-->

| Descoberta | O que docs/arquitetura.md diz | Decisão proposta | ADR proposto |
|------------|-------------------------------|------------------|--------------|
| [ex.: a feature precisa de uma fila a mais] | [ex.: só define a fila principal] | [ex.: criar fila de reprocessamento] | [ex.: ADR 22: fila de reprocessamento] |

## Project Structure

Estrutura do projeto.

### Documentação (desta feature)

```text
specs/[###-feature]/
├── plan.md              # Este arquivo (saída do /speckit-plan)
├── research.md          # Saída da Phase 0 (/speckit-plan)
├── data-model.md        # Saída da Phase 1 (/speckit-plan); só a fatia da feature
├── quickstart.md        # Saída da Phase 1 (/speckit-plan)
├── contracts/           # Saída da Phase 1 (/speckit-plan); só a fatia da feature
└── tasks.md             # Saída da Phase 2 (/speckit-tasks; NÃO é criado pelo /speckit-plan)
```

### Código-fonte (raiz do repositório)

<!--
  AÇÃO NECESSÁRIA: os projetos da solução e o papel de cada um estão em docs/arquitetura.md,
  seção "Camadas". Liste aqui só os projetos que esta feature cria ou altera, com os nomes
  de lá, e detalhe as pastas e os arquivos reais dentro de cada um. Projeto que não está em
  docs/arquitetura.md é uma descoberta.
-->

```text
src/
└── [Projeto de docs/arquitetura.md]/
    └── [pastas e arquivos desta feature]

tests/
└── [Projeto de teste de docs/arquitetura.md]/
    └── [pastas e arquivos desta feature]
```

**Decisão de estrutura**: [Registre os projetos e pastas tocados por esta feature,
citando os diretórios reais acima]

## Complexity Tracking

Registro de complexidade.

> Preencha SOMENTE se a Constitution Check tiver exceções que precisam de justificativa

| Violação | Por que é necessária | Alternativa mais simples rejeitada porque |
|----------|----------------------|-------------------------------------------|
| [ex.: projeto novo além dos de docs/arquitetura.md] | [necessidade atual] | [por que os projetos existentes não bastam] |
| [ex.: biblioteca fora da stack de docs/arquitetura.md] | [problema específico] | [por que a stack atual não basta] |
