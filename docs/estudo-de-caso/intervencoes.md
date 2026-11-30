# Intervenções humanas

Cada vez que a pessoa age além de aprovar um gate: corrige, decide algo que o agente não decidiu, edita um arquivo ou muda uma instrução. A aprovação simples de um gate também entra, para medir o tempo de espera.

Tipos: `gate` (aprovação de spec, liberação de implementação ou merge), `decisão` (escolha que o agente levou à pessoa), `correção de spec`, `correção de instrução`, `edição manual`.

| # | Data | Feature | Tipo | O quê | Por quê | Virou |
|---|---|---|---|---|---|---|
| 1 | 2026-11-30 | 000 | decisão | Liberou o passo 000 com autonomia total e pediu trabalho em paralelo | início do passo | prompt P2 |
| 2 | 2026-11-30 | 000 | correção de instrução | Apontou que os templates e o ROADMAP repetiam nomes de pastas e detalhes vindos do projeto anterior, e que o agente poderia se perder nas features | stack e estrutura repetidas fora de `docs/arquitetura.md`, sem regra que impedisse ler o código do `desafio-dotnet` | templates e ROADMAP passaram a apontar para `docs/arquitetura.md`; arquitetura declarada dona dos nomes. Prompt P3 |
| 3 | 2026-11-30 | 000 | correção de instrução | Pediu para revisar todos os `.md` e tirar das fontes de verdade o que vinha do projeto anterior, inclusive CLAUDE.md e ROADMAP | as fontes de verdade são o enunciado, a arquitetura, os ADRs e as specs | menções ao projeto anterior saíram de arquitetura, ADRs, constitution, templates, ROADMAP e CLAUDE.md; comparação foi para `docs/estudo-de-caso/comparacao.md`; FR passa a citar enunciado ou ADR como origem; CLAUDE.md aponta para a constitution e exclui `docs/estudo-de-caso/` das fontes. Prompt P4 |
| 4 | 2026-11-30 | 000 | correção de spec | Trouxe a revisão de outro agente (Codex) sobre o 000: decisões demais fixadas antes das specs, exposição de CPF no detalhe e na chave, data da NFS-e, garantia de entrega no RabbitMQ, rastreabilidade ambígua, aceite do 000, `Location` na 002 e estouro da soma do resumo | revisão independente antes do merge | todos os pontos acatados, exceto dois, com motivo no PR: manter o relatório de impacto no arquivo e a privacidade do corpo na fila de erro. Prompt P5 |
| 5 | 2026-11-30 | 000 | decisão | Escolheu o 000 enxuto: arquitetura só com o que cruza features, ADRs de detalhe local propostos e ratificados na feature | o agente levou a escolha entre 000 enxuto, mínimo ou completo | arquitetura reescrita; ADRs 5, 6, 11, 12, 14, 17, 18 e 20 propostos. Prompt P5 |
| 6 | 2026-11-30 | 000 | correção de instrução | Pediu para revisar também os commits | conferir o histórico antes do PR | commits da `main` conferidos, sem reescrita; commits do 000 separados por assunto. Prompt P6 |
