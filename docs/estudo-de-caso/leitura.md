# Leitura do estudo de caso

O que o agente entregou, com que retrabalho e com quanta intervenção humana, lido nos números do projeto. Os números entre crases têm fonte e são conferidos por um teste: vêm de [metricas.md](metricas.md), da [medição](metricas-medicao.md) (que mostra o cálculo) ou das contagens de [intervencoes.md](intervencoes.md). Quando uma frase interpreta, ela diz que é interpretação.

## O que o agente entregou

Uma pessoa definiu o desafio, aprovou as especificações e fez os merges. O agente escreveu o resto: código, testes, migrations, configuração, documentação, ADRs, commits e PRs.

| Feature | O que entrou | Commits | Testes novos |
|---|---|---|---|
| 000 | constituição, arquitetura, roadmap e `21` ADRs, sem código | `10` | `0` |
| 001 | fundação: API, autenticação por escopos, erros, saúde, OpenAPI, harness de testes | `24` | `119` |
| 002 | ingestão dos três leiautes de XML, cifra, HMAC, outbox | `19` | `218` |
| 003 | lista, detalhe, XML, alteração e exclusão | `20` | `137` |
| 004 | Worker, RabbitMQ, resumo diário, retries e fila de erro | `22` | `175` |
| 005 | teste de carga, integridade, contrato corrigido, matriz | `17` | `43` |
| 006 | script de métricas, README verificado com e sem Docker, leitura e status final | `10` | `19` |

Interpretação: o volume de testes acompanha o risco de cada feature (a ingestão e a mensageria têm mais, a carga e a entrega têm menos, porque o que entregam é medição e documentação). Os números de testes novos são contagens de cada PR, feitas na hora, e não saem do script.

## Com que retrabalho

Retrabalho aqui é o que quebrou depois de o agente dar uma fase por pronta, e o que o `/speckit-converge` ainda achou no fim.

| Feature | Falhas pegas na validação | Tarefas do converge |
|---|---|---|
| 001 | `5` | `3` |
| 002 | `3` | `2` |
| 003 | `3` | `1` |
| 004 | `6` | `1` |
| 005 | `4` | `2` |
| 006 | `3` | `3` |

- As tarefas do converge foram todas de gravidade baixa, e nas features 002 a 004 o converge rodou de novo e terminou em "Converged". Interpretação: o converge achou lacunas de documentação e de teste, e nenhum requisito sem implementação; isso depende de o agente também escrever as listas que o converge confere.
- As falhas da validação foram de integração entre peças (duas migrations ao mesmo tempo, um arquivo de configuração sobrescrevendo outro, uma corrida de topologia nos testes) e premissas do ambiente. Nenhuma foi de regra fiscal.
- Há `3` intervenções do tipo "processo", que são erros do próprio agente registrados por ele: um commit que entrou com testes falhando (004), um README reorganizado sem rodar a auditoria completa, que quebrou três verificações declaradas (005), e um arquivo de evidência com caminhos da máquina, achado pela varredura da própria 006. Há `3` do tipo "correção de spec" e `1` de "correção de documento".

## Com quanta intervenção humana

O registro tem `35` intervenções, até a decisão sobre o vazamento achado na 006, e o `metricas.md` mostra o número por feature.

| Tipo | Quantas |
|---|---|
| decisão | `14` |
| gate | `10` |
| correção de instrução | `3` |
| correção de spec | `3` |
| processo | `3` |
| revisão | `1` |
| correção de documento | `1` |

- As intervenções por feature caem da 000 e da 001 (`8` em cada) para a 002 e a 003 (`2` em cada) e sobem de novo na 004 (`4`) e na 005 (`3`), e ficam em `4` na 006. Interpretação: nas duas primeiras, a pessoa moldou as regras do jogo (instruções, fontes de verdade, estrutura); depois, delegou os gates 1 e 2 e passou a aprovar o merge, e as intervenções que sobraram foram decisões que o agente tomou para a pessoa vetar, uma revisão externa e correções do agente.
- Os `10` gates e as `14` decisões não são equivalentes a "revisão humana linha a linha": a partir da 002 os gates 1 e 2 foram delegados ao agente, e o que a pessoa fez foi o merge, o gate 3.
- A espera humana é pequena perto do trabalho do agente: na 001, o agente trabalhou `53,8` minutos e esperou a pessoa `7,5`; na 004, `100,8` e `34,7`; na 005, `90,9` e `27,8`. Interpretação: o agente passou a maior parte do tempo trabalhando sem esperar, e a espera cresce nas features em que ele pediu mais decisões e fez mais verificação.
- Na 006 a espera humana é `0,0` minuto e o tempo do agente `29,5`: a pessoa delegou os gates 1 e 2 e só voltou para autorizar uma instalação, e a medição conta a feature inteira como um turno só. Interpretação: o número diz mais sobre a delegação do que sobre o ritmo do trabalho.
- O tempo ocioso (pausas acima de 30 minutos, em que ninguém trabalhava) fica fora das duas colunas: `260,1` minutos, acumulados no fim da 002.

## Quanto custou em tokens

- Entre a 000 e a 005, a feature que mais consumiu foi a 001, com `131,1` milhões de tokens contando o cache, e a que menos consumiu foi a 000, com `25,9`.
- O que o agente de fato leu como entrada nova e escreveu é uma fração pequena disso: `0,3` milhão na 001 e na 002, `0,2` na 000 e na 003. O resto é cache lido de novo a cada resposta. Interpretação: o custo de uma sessão longa é dominado pelo contexto relido, e não pelo texto novo.
- A 006, com `43,0` milhões com cache e `0,1` de entrada e saída, é a mais curta em tokens novos entre as features com código, porque entrega medição e documentação.
- A 000 usou agentes auxiliares em paralelo (a intervenção `1` pediu trabalho em paralelo); é a que tem mais tokens de auxiliares, e a medição mostra a coluna separada.

## Onde o fluxo de SDD não foi seguido à risca

O projeto é todo feito pelo fluxo do Spec Kit (especificar, esclarecer, planejar, checklist, tarefas, análise, implementar, convergir, PR), com três exceções que o estudo precisa dizer:

- **Dois PRs sem especificação.** O PR do README (o sexto do repositório) e o que registra a decisão sobre o caminho de máquina no histórico (o nono) são ajustes de documentação que a pessoa pediu no meio do caminho. Passaram por revisão e por merge, mas não por especificação, plano e tarefas. Estão nas intervenções do tipo "correção de documento" e "decisão".
- **A 000 não é uma feature do Spec Kit.** É a constituição, a arquitetura, o roadmap e os ADRs, que o fluxo supõe prontos antes da primeira especificação.
- **Os gates 1 e 2 foram do agente.** A pessoa aprovou a especificação e a liberação da implementação só na 000 e na 001; da 002 em diante, delegou ao agente, que decidiu e registrou as decisões para a pessoa vetar. A pessoa fez o gate 3, o merge, em todos os PRs.

E uma limitação de processo que pesa na confiança: **os checklists de revisão de requisitos (segurança e privacidade) nunca foram revisados por uma pessoa.** São cinco listas, uma por feature a partir da 002, e nenhuma caixa está marcada, porque as caixas são da pessoa que revisa. Os checklists de qualidade da especificação, que o próprio agente mantém, estão todos marcados. Interpretação: as listas de requisitos foram geradas e os achados do agente foram fechados nas specs, mas o julgamento de uma pessoa sobre se os requisitos de segurança estão bons não foi dado.

## O que este estudo não consegue dizer

- **A linha da 006 vale até a última execução do script.** Os commits e a medição dela foram contados antes dos últimos commits do PR, e a linha não é atualizada depois.
- **Uma máquina, um agente, uma pessoa.** Os números vêm de uma execução com um modelo, uma pessoa e uma máquina. Não dizem como outra equipe, outro modelo ou outra pessoa se sairia.
- **Quem confere o agente é o próprio agente.** Os testes, a validação e a auditoria foram escritos pelo mesmo agente que escreveu o código. A única conferência independente registrada é a revisão externa de um segundo agente, e o gate 3, o merge, é uma pessoa.
- **As definições mandam nos números.** O tempo do agente inclui uma aprovação pedida no meio de um turno, e a espera humana só conta pausas de até 30 minutos. Outras definições dariam outros minutos. A [medição](metricas-medicao.md) mostra as definições.
- **Só entra o que tem transcrição.** O que foi feito antes da transcrição existir, ou fora do Claude Code, não aparece. Os commits vêm do git, e não da transcrição.
- **Não há linha de base.** Nada aqui compara o resultado com uma equipe sem agente, nem mede o custo em dinheiro.
- **Qualidade medida só pelo que o projeto mede.** Testes, auditoria de requisitos, carga e varredura de dependências. Uma falha que nenhum deles pega não está nestes números.
