# Roadmap

Features do sistema, em ordem, com os requisitos que cada uma atende. A forma final do sistema está em [docs/arquitetura.md](docs/arquitetura.md). O enunciado e os identificadores dos requisitos estão em [docs/desafio.md](docs/desafio.md).

Cada feature passa pelo fluxo do [CLAUDE.md](CLAUDE.md): spec, plano, tarefas, implementação, validação real e PR, com três aprovações humanas.

## Features

```
000 → 001 → 002 ─┬→ 003 ─┬→ 005 → 006
                 └→ 004 ─┘
```

003 e 004 dependem só da 002. São feitas em sequência, 003 primeiro, para não haver duas branches mexendo na mesma solução.

| Feature | Requisitos | ADRs propostos que ratifica | Checklist extra | Situação |
|---|---|---|---|---|
| 000 constitution, arquitetura, roadmap, ADRs e templates | todos, como desenho | | | feito (PR #1) |
| 001-fundacao | R5, R9, O2 | 5, 18, 20 (API) | | feito (PR #2) |
| 002-ingestao | R1, R2, R6, R7 | 6, 17 | segurança | feito (PR #3) |
| 003-gerenciamento | R4, R6 | 14 | segurança | feito (PR #4) |
| 004-processamento-assincrono | R3, R7, R8 | 11, 12, 20 (Worker) | confiabilidade | feito (PR #5) |
| 005-qualidade-e-performance | O1 | 22 | qualidade | feito (PR #7) |
| 006-entrega | E1 a E5 | | entrega | feito |

O `/speckit-checklist` roda além do `checklists/requirements.md` que o `/speckit-specify` já gera, só nas features marcadas.

Cada feature abaixo diz o escopo: o que passa a funcionar e onde está o desenho. Como fazer fica para o plano da feature, que lê `docs/arquitetura.md`. Este arquivo não repete desenho nem nomes.

### 001-fundacao

A solução sobe, autentica, responde erros no formato certo e tem testes e verificações do repositório, ainda sem regra de negócio.

- estrutura da solução, sem o Worker (arquitetura: Camadas; ADR 3)
- versões fixadas, licenças e auditoria, com `docs/dependencias.md` (ADR 21)
- autenticação e autorização com os escopos (arquitetura: Segurança; ADR 13)
- erros em ProblemDetails e modelo de resultado (arquitetura: Erros; ADR 5, ADR 16)
- health checks da API (ADR 20)
- documentação OpenAPI (R9)
- configuração validada na subida (ADR 18)
- banco com migrations aplicadas na subida, ainda sem tabelas de negócio (ADR 4)
- ambiente local com Docker e sem Docker
- harness dos três tipos de teste (arquitetura: Testes) e o script de rastreabilidade (constitution, princípio II)

### 002-ingestao

Envio de NF-e, CT-e e NFS-e, com o documento gravado uma vez só, protegido e com o evento pronto para sair.

- leitura e validação do XML (arquitetura: Regras fiscais; ADR 19)
- reenvio idempotente (ADR 6), com o `Location` do 201 conferido pelo valor, porque a rota de detalhe nasce na 003
- XML cifrado e CPF protegido no banco (arquitetura: Dados guardados, Segurança; ADR 7, ADR 8)
- evento gravado junto com o documento (ADR 9, ADR 10)
- data local da emissão (ADR 15)
- limite de envios (ADR 17)
- XMLs de exemplo (arquitetura: Regras fiscais)

### 003-gerenciamento

Consulta e manutenção dos documentos recebidos.

- listagem com filtros e paginação, com busca por CPF/CNPJ e chave via HMAC e filtro pela data local (arquitetura: Contrato público; ADR 8, ADR 15)
- detalhe e download do XML, com CPF mascarado fora do XML (arquitetura: Segurança; ADR 8, ADR 13)
- alteração de status e exclusão com concorrência (ADR 14)

### 004-processamento-assincrono

O evento sai para o RabbitMQ e vira resumo diário, com falhas tratadas.

- processo Worker (arquitetura: Visão geral, Camadas)
- publicação e limpeza do outbox (arquitetura: Evento; ADR 9)
- consumo idempotente e resumo diário (ADR 11)
- retries, DLQ e reconexão (ADR 12). Mensagem inválida chega à fila de erro só com metadados validados ou gerados pelo Worker, e o reprocessamento move só os eventos válidos que esgotaram as tentativas
- consulta do resumo (arquitetura: Contrato público)
- health checks do Worker (ADR 20)

### 005-qualidade-e-performance

- teste de carga nas condições e limites da arquitetura (Limites de desempenho)
- prova de integridade depois da carga com duas instâncias de cada processo (arquitetura: Limites de desempenho)
- matriz requisito → teste
- auditoria de vulnerabilidades e licenças
- ajustes de contrato e de operação apontados pela revisão externa de 2026-11-30 (`docs/estudo-de-caso/intervencoes.md`, intervenção 24), cada um com teste:
  - envio que não é `multipart/form-data`, inclusive `application/x-www-form-urlencoded`, responde 415, como manda a 002 (FR-018); hoje o formulário URL-encoded cai no 400
  - o OpenAPI do `POST /api/documents` declara o arquivo multipart e as respostas 201, 200 e de erro, para o envio funcionar pela tela de navegação
  - parâmetro de consulta desconhecido na lista e no resumo responde 400, em vez de ser ignorado com um 200 sem o filtro
  - a chave de busca (`Encryption:IndexKey`) pertence ao banco: o README diz que trocá-la num banco existente quebra a deduplicação, e um teste prova o reenvio depois de reiniciar a API com a mesma chave
  - o `docker-compose.yml` publica o PostgreSQL e o RabbitMQ só em `127.0.0.1`, porque usam a credencial padrão das imagens
  - o README diz que só o Worker usa o RabbitMQ e traz a justificativa do PostgreSQL do ADR 4 (R2)

### 006-entrega

- README com as quatro seções pedidas (E2 a E5) e instruções sem Docker obrigatório (E1)
- script de métricas que soma, por branch, tokens, tempo do agente e tempo de espera humana a partir das transcrições do Claude Code, e completa `docs/estudo-de-caso/metricas.md` de todas as features
- estudo de caso com as métricas e os números usados no cálculo, por branch. As transcrições do Claude Code ficam locais, como entrada do script, e não são publicadas, porque podem conter conteúdo de trabalho
- teste em clone limpo, com e sem Docker

## Requisito → feature

| Requisito | Resumo | Feature | ADRs |
|---|---|---|---|
| R1 | receber XML de NF-e, CT-e e NFS-e | 002 | 19 |
| R2 | armazenar e justificar SQL ou MongoDB | 002 | 4 |
| R3 | publicar evento e consumir com algo útil | 002 (outbox), 004 | 9, 10, 11 |
| R4 | listar, detalhar, atualizar e excluir | 003 | 8, 13, 14, 15, 16 |
| R5 | testes de unidade e integração com NUnit | 001 (harness), todas | |
| R6 | boas práticas com dados sensíveis | 002, 003 | 7, 8, 10, 13 |
| R7 | idempotência e reprocessamento seguro | 002, 004 | 6, 9, 11 |
| R8 | resiliência no consumo com retries | 004 | 12 |
| R9 | documentação mínima da API | 001 (OpenAPI), 006 (README) | |
| O1 | teste de carga | 005 | |
| O2 | teste de arquitetura | 001 | 3 |
| E1 a E5 | repositório público e README | 006 | |

## Fora do escopo

Ditos no README como limites conhecidos. O motivo de cada um está no ADR indicado.

| Item | ADR |
|---|---|
| validação além da listada (XSD, assinatura, SEFAZ, dígitos verificadores, versão do leiaute, coerência entre chave e campos) | 19 |
| eventos fiscais (cancelamento, carta de correção) | 19 |
| vários tenants na mesma instalação | 13 |
| recifrar conteúdos antigos | 7 |
| trocar a chave do HMAC | 8 |
| armazenamento de objetos para os XMLs | 4 |
| contador de limite compartilhado entre instâncias | 17 |
| alarme de fila de erro | 12 |
| OpenTelemetry e as demais ferramentas da constitution, princípio V | |
