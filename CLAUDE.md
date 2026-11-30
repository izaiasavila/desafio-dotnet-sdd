# desafio-dotnet-sdd

API .NET de documentos fiscais (NF-e, CT-e, NFS-e) construída com Spec-Driven Development: GitHub Spec Kit v1.4.5 + Claude Code. O repositório também é um estudo de caso: mede quanto um agente entrega a partir de especificações, com que retrabalho e com quanta intervenção humana.

## Onde está cada resposta

Cada pergunta tem um dono só. Se dois arquivos divergem, corrija primeiro o dono.

| Pergunta | Dono |
|---|---|
| O que foi pedido | `docs/desafio.md` |
| Regras que valem sempre | `.specify/memory/constitution.md` |
| Features, ordem, requisito → feature | `ROADMAP.md` |
| Decisões e nomes que valem para o sistema inteiro (processos, projetos, contrato público, evento, segurança, regras fiscais) | `docs/arquitetura.md` |
| Por que cada decisão | `docs/adr/` |
| Comportamento, critérios de aceite e detalhe de uma feature (tabelas, colunas, filas, configuração) | `specs/NNN-*/` |

Essas são as únicas fontes de uma feature. Não consulte outros repositórios. `docs/estudo-de-caso/` é o registro do estudo de caso (plano inicial, intervenções, prompts, métricas) e não é entrada de spec, plano nem código.

## Spec ativa

Antes de retomar uma feature, confira a branch com `git branch --show-current` e resolva a pasta da feature pelo Spec Kit:

```bash
SPECIFY_FEATURE_NO_PERSIST=1 bash .specify/scripts/bash/check-prerequisites.sh --paths-only
```

O Spec Kit resolve `FEATURE_DIR` pela variável `SPECIFY_FEATURE_DIRECTORY`, quando definida, ou pelo campo `feature_directory` de `.specify/feature.json`. Esse arquivo é local ao checkout e o `/speckit-specify` o preenche ao criar uma feature.

Se o estado local estiver ausente ou apontar para outra feature, confirme a pasta pelo nome da branch e pelo `spec.md`. Use `SPECIFY_FEATURE_DIRECTORY` para informar explicitamente a pasta confirmada no próximo comando do Spec Kit. Ao iniciar uma feature nova, use `/speckit-specify`.

Leia `spec.md` na pasta resolvida. Consulte `plan.md` e `tasks.md` quando existirem e confirme a aprovação do gate correspondente antes de avançar.

## Fluxo de cada feature

```
/speckit-specify → /speckit-clarify             → gate 1: a pessoa aprova a spec
/speckit-plan → /speckit-checklist (se há risco) → /speckit-tasks → /speckit-analyze
                                                → gate 2: a pessoa libera a implementação
/speckit-implement (por fase) → /speckit-converge até "Converged"
build, testes, format, auditoria, CI
PR                                              → gate 3: a pessoa revisa e faz o merge
```

Resumo. O dono das regras do fluxo, dos gates, dos commits, do registro de intervenções e dos critérios de conclusão é a constitution. Leia-a antes de qualquer trabalho.

## Regras de trabalho

- O agente escreve tudo: código, testes, migrations, configuração, documentação, ADRs, commits e PRs. A pessoa aprova os gates e faz o merge
- O `/speckit-specify` cria a branch da feature. Os hooks de commit registram as alterações ao fim de cada etapa do Spec Kit na branch de trabalho. Use Conventional Commits em português e inclua o trailer `Co-authored-by` da IA no arquivo da mensagem.
- Antes de executar um comando com commit automático, confira a branch e o diff. O hook Git inclui todas as alterações pendentes, então preserve mudanças alheias à etapa em uma árvore de trabalho separada ou faça um commit explícito só dos arquivos da etapa. Na `main`, qualquer alteração deve passar por uma branch e um PR.
- Spec, plano, tarefas e ROADMAP citam a seção de `docs/arquitetura.md` em vez de repetir o que está lá
- O detalhe que a arquitetura não define nasce no plano da feature. Se ele afeta outra feature, vira ADR e entra na arquitetura no mesmo PR

<!-- SPECKIT START -->
<!-- SPECKIT END -->
