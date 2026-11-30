# Checklist de privacidade e confiabilidade: Entrega

**Objetivo**: avaliar se os requisitos de privacidade das transcrições, de confiabilidade da medição e de verificação da entrega estão completos, claros, consistentes e verificáveis, para a revisão do PR
**Criado em**: 2026-11-30
**Feature**: [spec.md](../spec.md)

**Nota**: este checklist é gerado pelo comando `/speckit-checklist` a partir do contexto e dos requisitos da feature.
**Responsável pela revisão**: este checklist é um artefato de revisão da qualidade dos requisitos e pertence a quem revisa. Marque um item com `[x]` só quando quem revisa concluir que o critério de qualidade do requisito foi atendido.
**Significado da marcação**: `[x]` quer dizer que o critério foi revisado e atendido quanto à qualidade do requisito. Não quer dizer que a implementação está concluída.

**Escopo**: transcrições só locais, o que o script lê e grava, recusa de pasta dentro do repositório, determinismo, definições do cálculo, casos de borda da medição, leitura do estudo de caso, varredura do repositório e verificação do README com e sem Docker. **Profundidade**: padrão. **Público**: revisão do PR.

## Privacidade das transcrições

- [ ] CHK001 Os requisitos dizem que as transcrições nunca saem da máquina, sem depender de quem roda o script lembrar disso? [Completeness, Spec §FR-014, FR-015]
- [ ] CHK002 A lista do que o script pode ler é fechada (campos de estrutura) e a do que ele nunca grava nem mostra é enumerada (texto, entrada de ferramenta, caminho, nome de usuário, identificador de sessão)? [Clarity, Spec §FR-014]
- [ ] CHK003 "Nem em mensagem de erro" cobre também a tela e o arquivo de resultado, e há um critério verificável (um texto marcante posto de propósito)? [Measurability, Spec §SC-004]
- [ ] CHK004 A recusa da pasta dentro do repositório diz o que conta como "dentro" (a pasta e as subpastas, pelo caminho completo) e o que acontece com os arquivos (nada é lido nem alterado)? [Clarity, Spec §FR-015]
- [ ] CHK005 O nome de branch que aparece no resultado é reconhecido como publicável, e os nomes de branch que não são de feature não vazam trabalho em andamento? [Assumption, Spec §FR-013]
- [ ] CHK006 Está dito onde as transcrições ficam por padrão e que a pasta padrão não vira um caminho de máquina em algum comando documentado? [Gap, Spec §Assumptions]
  - _Achado do agente: coberto no plano (R1), que usa a pasta do Claude Code do projeto atual por padrão. A spec só diz "uma pasta indicada"; sem mudança, porque o padrão é decisão de plano._

## Definições e determinismo

- [ ] CHK007 Token, tempo do agente, espera humana e ocioso têm definição escrita com o limite de ociosidade, e a definição fica junto do resultado? [Clarity, Spec §FR-010]
- [ ] CHK008 A regra de atribuir uma mensagem a uma branch cobre a mensagem sem branch e a branch que não é de feature? [Coverage, Spec §Edge Cases, FR-013]
- [ ] CHK009 "Mesmo resultado byte a byte" vale entre máquinas e entre sistemas, sem data, ordem ou separador que mude? [Measurability, Spec §FR-011]
- [ ] CHK010 O tratamento de mensagens repetidas e de resumo de compactação diz qual valor vale quando as linhas repetidas divergem? [Ambiguity, Spec §FR-012]
  - _Achado do agente: a spec diz "contam uma vez" sem dizer qual valor; o plano (R2) fixa o maior de cada campo. Fica no plano._
- [ ] CHK011 A soma por sessão (e não por relógio de parede) está dita para duas sessões ao mesmo tempo? [Edge Case, Spec §Edge Cases]
  - _Achado do agente: lacuna real. Acrescentado o caso de borda na spec._
- [ ] CHK012 "Sem transcrição" é distinguível de zero na tabela e nos totais, e a regra de quando cada um aparece é explícita? [Clarity, Spec §FR-016]
- [ ] CHK013 O tempo do agente e a espera humana dizem o que fazem com uma aprovação pedida no meio de um turno, e o limite desse viés está escrito? [Ambiguity, Spec §Assumptions]

## Estudo de caso

- [ ] CHK014 A leitura exige número e fonte em cada afirmação, e o que "citado" quer dizer é verificável (número entre crases)? [Measurability, Spec §FR-018, SC-005]
  - _Achado do agente: a spec dizia "todo número" e o teste confere os que estão entre crases. Acrescentada a premissa._
- [ ] CHK015 Os limites do estudo (uma máquina, um agente, uma pessoa, definições) estão enumerados e não são só uma frase genérica? [Completeness, Spec §FR-019]
- [ ] CHK016 O que "retrabalho" e "intervenção humana" contam está definido com as fontes (falhas pegas, tarefas do converge, erros do agente; gates, correções, decisões)? [Clarity, Spec §FR-018]
- [ ] CHK017 A coluna de commits tem fonte única (o git), com a regra do merge e o caso da feature em andamento? [Consistency, Spec §FR-017, Edge Cases]
  - _Achado do agente: faltava o caso da feature em andamento (a própria 006). Acrescentado nos casos de borda._
- [ ] CHK018 Os registros de intervenções e de prompts vão até a 006 e o PR lista os FR atendidos, de forma que se confira por uma regra e não por leitura? [Measurability, Spec §FR-020]

## Entrega e README

- [ ] CHK019 A verificação do README num clone novo diz o que "novo" quer dizer (sem os segredos da máquina, sem contêineres antigos, pasta que o Docker consiga montar)? [Clarity, Spec §FR-003, FR-004]
- [ ] CHK020 O que fazer quando o caminho sem Docker não pode ser verificado (sem PostgreSQL e RabbitMQ nativos e sem autorização para instalar) está escrito, com o que a evidência precisa dizer? [Exception Flow, Spec §FR-003]
- [ ] CHK021 Os pré-requisitos que o README exige (SDK, PostgreSQL, RabbitMQ, `openssl`, `curl`, `python3`) estão enumerados em um lugar e coincidem com o que os comandos usam? [Consistency, Spec §FR-004]
- [ ] CHK022 A regra de links diz como tratar âncora, link para pasta e link externo, sem deixar a conferência ambígua? [Clarity, Spec §FR-005]
- [ ] CHK023 A varredura do repositório lista o que procura (segredo, caminho de máquina, e-mail pessoal) e o que permite (os endereços `noreply`), sem repetir o texto achado na falha? [Completeness, Spec §FR-008, SC-006]
- [ ] CHK024 A lista de melhorias e a lista "Fora do escopo" do ROADMAP têm um dono único, e o requisito diz qual vence se divergirem? [Consistency, Spec §FR-007]
- [ ] CHK025 O que a feature NÃO faz (publicar transcrições, reescrever histórico, custo em dinheiro, CI) está dito como fora do escopo? [Assumption, Spec §Assumptions]

## Notas

- Marque um item com `[x]` só depois que a revisão confirmar que o critério de qualidade do requisito foi atendido
- Deixe desmarcados os itens que ainda pedem esclarecimento, correção ou avaliação de quem revisa
- O `/speckit-implement` lê o estado das caixas como um gate e não pode alterar as marcações
- `checklists/requirements.md` tem um ciclo de vida próprio, mantido pelo `/speckit-specify` e pelo `/speckit-clarify`
- Registre comentários e achados junto do item
- Os itens são numerados em sequência para facilitar a referência
