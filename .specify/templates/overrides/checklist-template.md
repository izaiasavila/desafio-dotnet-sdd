# Checklist de [TIPO DO CHECKLIST]: [NOME DA FEATURE]

**Objetivo**: [Descrição curta do que este checklist cobre]
**Criado em**: [DATA]
**Feature**: [Link para spec.md ou documentação relevante]

**Nota**: este checklist é gerado pelo comando `/speckit-checklist` a partir do contexto e dos requisitos da feature.
**Responsável pela revisão**: este checklist é um artefato de revisão da qualidade dos requisitos e pertence a quem revisa. Marque um item com `[x]` só quando quem revisa concluir que o critério de qualidade do requisito foi atendido.
**Significado da marcação**: `[x]` quer dizer que o critério foi revisado e atendido quanto à qualidade do requisito. Não quer dizer que a implementação está concluída.

<!--
  ============================================================================
  IMPORTANTE: os itens abaixo são EXEMPLOS, só para ilustrar.

  O comando /speckit-checklist DEVE substituí-los por itens reais, com base em:
  - o pedido específico de checklist feito pelo usuário
  - os requisitos da feature em spec.md
  - o contexto técnico em plan.md
  - os detalhes de implementação em tasks.md

  Mantenha o formato do item exatamente como "- [ ] CHK001 ...": o /speckit-implement
  conta as linhas "- [ ]", "- [x]" e "- [X]", e os IDs CHK### continuam em sequência.

  NÃO mantenha estes itens de exemplo no checklist gerado.
  ============================================================================
-->

## [Categoria 1]

- [ ] CHK001 Primeiro item, com ação clara
- [ ] CHK002 Segundo item
- [ ] CHK003 Terceiro item

## [Categoria 2]

- [ ] CHK004 Outro item da categoria
- [ ] CHK005 Item com critério específico
- [ ] CHK006 Último item desta categoria

## Notas

- Marque um item com `[x]` só depois que a revisão confirmar que o critério de qualidade do requisito foi atendido
- Deixe desmarcados os itens que ainda pedem esclarecimento, correção ou avaliação de quem revisa
- O `/speckit-implement` lê o estado das caixas como um gate e não pode alterar as marcações
- `checklists/requirements.md` tem um ciclo de vida próprio, mantido pelo `/speckit-specify` e pelo `/speckit-clarify`
- Registre comentários e achados junto do item
- Aponte para os recursos e a documentação relevantes
- Os itens são numerados em sequência para facilitar a referência
