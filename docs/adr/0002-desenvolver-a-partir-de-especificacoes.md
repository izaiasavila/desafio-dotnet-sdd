# 2. Desenvolver a partir de especificações

Data: 2026-11-30

## Status

Aceito

## Contexto

O repositório é também um estudo de caso: mede quanto um agente de IA entrega a partir de especificações, com que retrabalho e com quanta intervenção humana. Para a medida valer, o agente precisa de fontes estáveis e sem contradição, e cada pergunta precisa de um lugar só para ser respondida.

## Decisão

Usar o GitHub Spec Kit 1.4.5 com o Claude Code. Cada pergunta tem um dono só, listado na tabela do `CLAUDE.md`: enunciado, constitution, ROADMAP, arquitetura, ADRs e specs.

`docs/arquitetura.md` guarda só as decisões que várias features usam. O detalhe de cada fatia nasce no plano da feature, para que a spec e o plano de cada uma derivem a solução do enunciado.

O Spec Kit não tem um arquivo global de arquitetura: o `/speckit-plan` lê só a spec e a constitution. Um override do template do plano, em `.specify/templates/overrides/`, manda todo plano ler `docs/arquitetura.md` e detalhar a fatia da feature.

Os templates de spec, plano, tarefas e checklist ganham override em português, porque o Spec Kit não tem opção de idioma e uma regra de idioma só na constitution se perde entre comandos (issue #1239 do spec-kit).

Extensões instaladas: `git` (branch por feature) e `agent-context` (seção do Spec Kit no `CLAUDE.md`). Nenhuma extensão da comunidade.

Cada feature passa por três aprovações humanas: a spec, a liberação da implementação e o merge do PR.

## Consequências

Uma divergência entre dois arquivos se corrige primeiro no dono.

Mudança de comportamento começa pela spec. Código que nenhuma spec pede não entra.

O custo do método aparece nas métricas: tokens e tempo gastos em spec, plano e tarefas contam junto com o código.
