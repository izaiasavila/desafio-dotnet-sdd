# Pesquisa: Entrega

Decisões da Phase 0. Cada uma diz o que foi escolhido, por quê e o que foi descartado. O que só a execução confirma está marcado como "confirmar".

## R1. Onde mora o script e o que ele lê

**Decisão**: `tools/metricas.cs`, arquivo único como `tools/rastreabilidade.cs`. Opções: `--transcricoes <pasta>` (padrão: a pasta do Claude Code do projeto atual, `~/.claude/projects/<caminho do repositório com / trocado por ->`), `--ociosidade <minutos>` (padrão 30), `--atualizar` (completa `metricas.md`), `--commits` (só os commits pelo git) e `--raiz <pasta>` (a raiz do repositório, para os testes). Lê os `.jsonl` da pasta e os de `<sessão>/subagents/`.

**Por quê**: é o formato do script que o projeto já usa, sem pacote novo. A pasta padrão evita o usuário passar um caminho de máquina que acabaria em algum comando documentado.

**Descartado**: um projeto .NET (mais um csproj para uma ferramenta de uso raro); Python (a constitution fixa a stack em .NET).

## R2. Contar uma vez só

**Decisão**: o `message.id` identifica uma resposta do agente. Cada linha de transcrição traz um bloco dela, com o mesmo `usage`; quando as linhas divergem (a contagem de saída cresce durante a resposta), vale o maior valor de cada campo. Só linhas `assistant` com `message.usage` contam. Uma linha `user` com `isCompactSummary` é o resumo da compactação e não soma nada.

**Por quê**: numa sessão real, 1.868 linhas `assistant` têm só 880 identificadores diferentes; somar linha a linha contaria mais de duas vezes.

**Confirmar**: o maior valor por campo em vez do último, num teste com valores que crescem.

## R3. Agentes auxiliares

**Decisão**: os arquivos de `<sessão>/subagents/` entram como tokens da branch registrada neles, em colunas separadas ("auxiliares"), e não entram no tempo do agente (decisão do clarify).

**Por quê**: o agente principal espera pelos auxiliares ou segue em paralelo; o tempo que a pessoa esperou já está no turno do principal.

## R4. Atribuir uma mensagem a uma branch

**Decisão**: cada linha `user` e `assistant` traz `gitBranch`. A branch `NNN-nome` vira a feature `NNN`; qualquer outra (`main`, `docs/...`) vira "fora de feature". Uma linha sem branch herda a da linha anterior do mesmo arquivo; antes da primeira com branch, fica "fora de feature".

**Por quê**: as transcrições reais trazem a branch em toda mensagem de conversa e em nenhuma linha de apoio (modo, instantâneos).

## R5. Tempo do agente, espera humana e ocioso

**Decisão**: só o arquivo principal de cada sessão. Uma **mensagem humana** é uma linha `user` com texto, que não é meta (`isMeta`), nem resultado de ferramenta, nem resumo de compactação. O **turno** vai da mensagem humana até a última linha `user` ou `assistant` antes da próxima mensagem humana.

- **tempo do agente** = a duração do turno, somada por intervalos entre eventos consecutivos, cada um à branch do evento em que termina (um turno pode atravessar branches: o agente mescla um PR e abre a feature seguinte no mesmo turno; a primeira medição real, que somava o turno inteiro à branch onde ele começou, deu 0 minutos à 006);
- **espera humana** = horário da mensagem humana seguinte − fim do turno, quando é de até 30 minutos, somado à branch em que o turno terminou;
- **ocioso** = o mesmo intervalo, quando passa de 30 minutos. Não entra em nenhum dos dois.

O último turno de uma sessão não tem espera depois dele.

**Por quê**: é a leitura mais simples de "o agente trabalhou" e "a pessoa decidiu". Uma aprovação pedida no meio de um turno conta como tempo do agente, o que superestima o trabalho dele e subestima a espera; o limite está escrito no estudo.

**Confirmar**: o somatório de tempo do agente + espera + ocioso de uma sessão bate com o horário da última mensagem menos o da primeira.

## R6. Tokens

**Decisão**: quatro colunas por branch: entrada (`input_tokens`), saída (`output_tokens`), criação de cache (`cache_creation_input_tokens`) e leitura de cache (`cache_read_input_tokens`), mais o total das quatro. A coluna "Tokens" de `metricas.md` mostra "entrada e saída" e "total com cache", em milhões com uma casa decimal.

**Por quê**: a leitura de cache domina o total e esconde o que o agente de fato produziu e leu de novo; mostrar os dois deixa o leitor escolher.

## R7. Privacidade do resultado

**Decisão**: o script só deserializa os campos `type`, `gitBranch`, `timestamp`, `isMeta`, `isSidechain`, `isCompactSummary`, `toolUseResult` (só a presença), `message.id` e `message.usage`. Nunca guarda texto, `cwd`, `sessionId`, `slug`, `aiTitle` ou entrada de ferramenta. A mensagem de erro de uma linha ilegível diz só quantas foram. O resultado traz nomes de branch de feature, números e as definições.

**Por quê**: FR-014. As transcrições têm trabalho e caminhos da máquina.

**Teste**: transcrições de exemplo com um texto marcante, um caminho de máquina, um nome de usuário e um identificador de sessão em todos os campos que não são de estrutura. Nada disso pode aparecer no arquivo gerado, na tela nem no erro.

## R8. Recusar pasta dentro do repositório

**Decisão**: o script resolve o caminho completo da pasta de entrada e o da raiz do repositório (`git rev-parse --show-toplevel`, ou `--raiz`) e recusa se a pasta estiver dentro dela, com código de saída 2 e sem ler nada.

**Por quê**: FR-015. Impede copiar transcrições para uma pasta que alguém depois versiona por engano.

## R9. A lista de melhorias do README

**Decisão**: a seção "Possíveis melhorias com mais tempo" lista, nesta ordem, cada item de "Fora do escopo" do ROADMAP com o ADR (validação além da listada, eventos fiscais, vários tenants, recifrar, trocar a chave do HMAC, armazenamento de objetos, contador compartilhado, alarme de fila de erro, OpenTelemetry e as demais ferramentas da constitution), e depois dois itens de continuidade que a 005 deixou: a API criar o banco que não existe e um provedor de identidade real. Nada que as etapas já entregaram.

**Por quê**: FR-007. O ROADMAP é o dono do que ficou fora do escopo.

## R10. Links e varredura do repositório

**Decisão**: três testes em `tests/FiscalDocuments.ArchitectureTests`, que já leem arquivos do repositório:

- `DocumentationLinksTests`: lê os links `[texto](caminho)` de `README.md` e de `docs/estudo-de-caso/*.md`, ignora `http(s)` e e-mail, confere o arquivo e, se há `#âncora`, o título (regra de âncora do GitHub: minúsculas, espaços viram hífen, pontuação sai);
- `PublicRepositoryTests`: lista os arquivos versionados por `git ls-files` e procura o prefixo de pasta pessoal do macOS, do Linux e do Windows e endereço de e-mail, com uma lista fechada de permitidos (`noreply@anthropic.com`, `*@users.noreply.github.com`);
- `CaseStudyNumbersTests`: todo número entre crases em `leitura.md` existe em `metricas.md`, `metricas-medicao.md` ou nas contagens de `intervencoes.md`.

**Por quê**: FR-005, FR-008, SC-005. A segurança do estudo depende de ninguém ter que lembrar de conferir.

**Confirmar**: que os arquivos de evidência já guardados não trazem caminho de máquina (a conferência pode achar casos antigos e pede correção).

## R11. O caminho sem Docker

**Decisão**: seguir o README com PostgreSQL 17 e RabbitMQ 4 nativos. A máquina de desenvolvimento ainda não os tem. Instalá-los (por exemplo `brew install postgresql@17 rabbitmq`) muda a máquina da pessoa, então o agente pede a autorização antes. Sem ela, a evidência registra o caminho sem Docker como não verificado de ponta a ponta e diz o que foi conferido (a suíte de testes com as variáveis `FISCAL_TESTS_*` apontando para instâncias fora do Compose do projeto).

**Por quê**: a decisão do clarify. Dar o caminho por conferido sem tê-lo seguido seria o erro que o PR #6 cometeu.
