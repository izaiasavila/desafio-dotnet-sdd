# desafio-dotnet-sdd

API .NET de documentos fiscais (NF-e, CT-e, NFS-e) construída com Spec-Driven Development: GitHub Spec Kit v1.4.5 + Claude Code. O repositório também é um estudo de caso: mede quanto um agente entrega a partir de especificações, com que retrabalho e com quanta intervenção humana.

## Onde está cada resposta

Cada pergunta tem um dono só. Se dois arquivos divergem, corrija primeiro o dono.

| Pergunta | Dono |
|---|---|
| O que foi pedido | `docs/desafio.md` |
| Regras que valem sempre | `.specify/memory/constitution.md` |
| Features, ordem, requisito → feature | `ROADMAP.md` |
| Forma final do sistema (camadas, dados, endpoints, evento, segurança, regras fiscais) | `docs/arquitetura.md` |
| Por que cada decisão | `docs/adr/` |
| Comportamento e critérios de aceite de uma feature | `specs/NNN-*/` |
| Plano aprovado antes do início, com as decisões D1 a D6 | `docs/estudo-de-caso/plano-aprovado.md` |

## Fluxo de cada feature

```
/speckit-specify → /speckit-clarify             → gate 1: a pessoa aprova a spec
/speckit-plan → /speckit-checklist (se há risco) → /speckit-tasks → /speckit-analyze
                                                → gate 2: a pessoa libera a implementação
/speckit-implement (por fase) → /speckit-converge até "Converged"
build, testes, format, auditoria, CI
PR                                              → gate 3: a pessoa revisa e faz o merge
```

Não avance por um gate sem a aprovação explícita. Não faça merge: quem faz é a pessoa, no GitHub.

## Regras de trabalho

- O agente escreve tudo: código, testes, migrations, configuração, documentação, ADRs, commits e PRs
- Mudança de comportamento começa pela spec. Não implemente o que nenhuma spec pede
- Teste vem antes do código. Não altere um teste para fazer uma implementação passar; se o teste está errado, a spec muda primeiro e o PR diz isso
- Um resultado só vale com a saída real do comando. `/speckit-analyze` não substitui `dotnet build` e `dotnet test`
- Registre cada intervenção humana em `docs/estudo-de-caso/intervencoes.md` e os prompts relevantes em `docs/estudo-de-caso/prompts.md`
- Tudo em português do Brasil: specs, planos, tarefas, ADRs, mensagens e commits (Conventional Commits, descrição no imperativo)
- Commits e PRs levam a atribuição de IA. Datas reais, sem reescrever o histórico da `main`
- A `main` só recebe mudanças por PR
- Nenhum dado pessoal real no repositório. CPF e CNPJ de exemplo são sequências com dígito verificador válido
- O projeto `desafio-dotnet` é referência de comportamento. Não copie código dele

<!-- SPECKIT START -->
<!-- SPECKIT END -->
