# Métricas por feature

Registro do estudo de caso. Cada feature acrescenta a sua linha no PR dela. As colunas de tokens e de tempo saem do script de métricas da 006, que lê as transcrições do Claude Code por branch. Até lá, ficam "a medir".

| Feature | Commits | PRs | Testes novos | Tarefas do converge | Falhas pegas na validação | ADRs novos ou alterados | Intervenções | Tokens | Tempo do agente | Espera humana |
|---|---|---|---|---|---|---|---|---|---|---|
| 000 | 10 | 1 | 0 | não se aplica | não se aplica | 21 criados | 8 (1 a 8 em `intervencoes.md`; o merge foi delegado ao agente) | a medir | a medir | a medir |
| 001 | 22 | 1 | 119 | 3 (T070 a T072, todas de gravidade baixa) | 5 (404 anônimo com a política que nega, 404 de caminho com extensão, `user-secrets` entrando nos testes, controle negativo de camada com premissa falsa, e a premissa do CI, que a conta não suporta) | 4 (ADRs 5, 18 e 20 aceitos; 21 ajustado) e a constitution 1.1.0 | 8 (9 a 16 em `intervencoes.md`; o merge foi delegado ao agente) | a medir | a medir | a medir |
| 002 | 18 | 1 | 218 | 2 (T073 e T074, ambas de gravidade baixa; depois, "Converged") | 3 (corrida entre instâncias com duas migrations, leitura que descartava o DOCTYPE, multipart quebrado respondendo 500) | 3 (ADRs 6 e 17 aceitos; ADR 5 com 413 e 415) | 2 (17 e 18 em `intervencoes.md`; gates 1 e 2 delegados) | a medir | a medir | a medir |
| 003 | 20 | 1 | 137 | 1 (T069, de gravidade baixa; depois, "Converged") | 3 (o EF gerou a coluna `xmin`, que é de sistema; o pacote de log não chegava à Application e quebraria a regra de pacote novo; teste meu conferia um valor que está no texto da regra) | 1 (ADR 14 aceito) | 2 (20 e 21 em `intervencoes.md`; gates 1 e 2 delegados) | a medir | a medir | a medir |
| 004 | a contar no PR | 1 | 175 | a medir (converge pendente) | 6 (o `appsettings.json` do Worker sobrescrevia o da Api nos testes de unidade; o MediatR registrava todos os casos de uso nos dois processos e a validação da subida recusou a Api e o Worker; a corrida da topologia nos testes deu falha intermitente; o cliente do RabbitMQ acrescenta `x-dotnet-pub-seq-no` às cópias; um commit entrou com 3 falhas; um commit levou uma edição do README que não era do agente) | 3 (ADRs 11 e 12 aceitos com ajustes; ADR 20 aceito para o Worker) | 4 (22 a 25 em `intervencoes.md`; a 24 é a revisão externa do Codex) | a medir | a medir | a medir |
| 005 | a contar no PR | 1 | 43 (12 de unidade, 6 de arquitetura e 25 de integração; mais 2 scripts do k6 e o comando da carga) | a medir (converge pendente) | 4 (o k6 do contêiner só alcança as APIs por `host.docker.internal`; o CPF mascarado serviu de filtro de emitente na carga e deu 400; o semeador duplicava os tipos de exemplo ao ser referenciado pelos testes; três verificações do README quebradas pelo PR #6) | 1 (ADR 22) | 3 (28 a 30 em `intervencoes.md`) | a medir | a medir | a medir |

Definições:

- Commits: commits da branch da feature, sem o merge.
- Testes novos: testes acrescentados pela feature, contados pelo `dotnet test --list-tests`.
- Tarefas do converge: tarefas que o `/speckit-converge` acrescentou ao `tasks.md`.
- Falhas pegas na validação: build, teste, format ou auditoria que falhou depois do agente dar a fase por pronta.
- ADRs novos ou alterados: inclui a ratificação ou o ajuste de um ADR proposto.
