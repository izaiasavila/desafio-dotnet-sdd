# Plano aprovado: desafio-dotnet-sdd

Plano aprovado em 2026-11-30, antes do primeiro commit. Fica aqui como registro: o que vale no dia a dia está nos donos listados na seção 3.

## 1. Contexto e objetivo

O `desafio-dotnet` foi entregue (87 commits, 13 PRs, 11 migrations, 16 ADRs, 99 testes). O `desafio-dotnet-sdd` é um repositório público novo que demonstra um processo completo de engenharia com Spec-Driven Development: GitHub Spec Kit v1.4.5 + Claude Code. A tese a demonstrar: com especificações bem definidas, o agente entrega um sistema completo, seguro e testado, com menos retrabalho e pouca intervenção humana.

O projeto original é referência funcional e de aprendizado. Nenhum código é copiado dele. Só os três XMLs fictícios de `docs/exemplos` são reaproveitados.

Decisões já tomadas e mantidas: Spec Kit; o agente implementa tudo (código, testes, migrations, ADRs, commits, PRs); tudo do método versionado, com atribuição de IA; desenho a partir do enunciado e do sistema final, não da ordem antiga.

## 2. Avaliação das suas sugestões

| Sugestão | Veredito | Motivo |
|---|---|---|
| Blueprint global antes da 001 | Aceita, com forma enxuta | O Spec Kit não tem arquivo global de arquitetura: o `/speckit-plan` lê só a spec e a constitution. Ver seção 3 |
| 6 features, outbox na ingestão, assíncrono + resiliência juntos | Aceita | Separar consumidor e retry repetiria o retrabalho: o consumidor seria escrito e depois alterado |
| KeyId na cifra | Aceita | Custa uma coluna e um dicionário de chaves na configuração, e permite trocar a chave sem recifrar tudo. Reverte a decisão do repo de estudo |
| CPF com HMAC, inclusive na chave de acesso | Aceita com desenho mais simples (decisão D1) | HMAC para busca + valor mascarado, sem segundo texto cifrado por coluna |
| Escopo próprio para o XML | Aceita (D2) | Uma policy a mais; o XML tem endereço e itens, bem mais que o detalhe |
| Health checks, ProblemDetails, CI e arquitetura na fundação | Aceita | |
| Checklist em toda feature | Parcial | O `specify` já gera `checklists/requirements.md`. `/speckit-checklist` extra só onde há risco: segurança (002, 003) e confiabilidade (004) |
| Limpeza do inbox | Não limpar | Uma linha (uuid) por documento. Sem limpeza, a idempotência vale para qualquer mensagem antiga, inclusive as que voltam da DLQ. Só o outbox já enviado é limpo |
| Licenças só MIT/Apache | Corrigida | O projeto usa Npgsql (PostgreSQL License) e NSubstitute (BSD-3). Lista aprovada na seção 7 |
| Tempo e custo do baseline | Limitada | Não foram medidos, e as datas dos commits não medem tempo de trabalho. Ver seção 10 |
| OpenTelemetry, Respawn, Aspire, MassTransit, tentativas e dead-letter no outbox, health de atraso do outbox | Não adotar | Aparecem nas referências, mas o enunciado não pede. Fere KISS/YAGNI |

## 3. Artefatos globais e fonte única da verdade

Cada pergunta tem um dono só. Uma divergência é corrigida primeiro no dono.

| Artefato | Responde | Mecanismo nativo do Spec Kit |
|---|---|---|
| `docs/desafio.md` | O que foi pedido (enunciado literal, itens numerados R1 a R9, O1, O2, E1) | passado ao `/speckit-constitution` e ao `/speckit-specify` |
| `.specify/memory/constitution.md` | Regras que valem sempre | lido por plan, tasks, analyze, implement e converge; violação é CRITICAL |
| `ROADMAP.md` | Features, dependências, requisito → feature, original × melhoria | how-to oficial "spec of specs" |
| `docs/arquitetura.md` (blueprint) | Forma final do sistema: camadas, modelo de dados, tabela de endpoints, contrato do evento, segurança, regras fiscais, NFRs | override de `plan-template.md` em `.specify/templates/overrides/` manda todo `/speckit-plan` ler este arquivo |
| `docs/adr/` | Por que cada decisão | escritos junto com o blueprint; ADR novo só se uma feature revelar decisão nova (isso conta como descoberta) |
| `specs/NNN/` | Comportamento e critérios de aceite da feature | fluxo normal; `data-model.md` e `contracts/` detalham só a fatia da feature e apontam para o blueprint |

Os templates de spec, plan e tasks ganham override em português, porque o Spec Kit não tem opção de idioma e a regra de idioma na constitution é esquecida entre comandos (issue #1239). Extensões: `git` (branch por feature) e `agent-context` (CLAUDE.md). Nenhuma extensão da comunidade.

## 4. Features e dependências

```
blueprint → 001 → 002 → 003 ─┐
                    └──→ 004 ─┴→ 005 → 006
```

| Feature | Requisitos | Entrega | Migration |
|---|---|---|---|
| `000` Constitution + blueprint + ROADMAP + ADRs (PR de documentos) | todos, como desenho | seção 3 | |
| `001-fundacao` | R5, R9, O2 | solução em camadas, `Directory.Build.props` e `Directory.Packages.props`, JWT com escopos e política padrão que nega, ProblemDetails global (inclusive 401/403/429), `/health/live` e `/health/ready`, OpenAPI + Scalar, opções validadas na subida, migration com lock, compose, harness de testes, NetArchTest, CI | |
| `002-ingestao` | R1, R2, R6, R7 | upload de NF-e, CT-e e NFS-e; leitor com validação estrutural; modelo completo do documento; idempotência por tipo + chave + SHA-256; XML cifrado com KeyId; evento gravado no outbox no mesmo `SaveChanges`; limite de envios | 1 (documents, document_contents, outbox_messages) |
| `003-gerenciamento` | R4, R6 | listagem com filtros e paginação, detalhe com ETag, download do XML com escopo próprio e log de quem pediu, PATCH com If-Match e transição válida, exclusão lógica com tratamento de concorrência | |
| `004-processamento-assincrono` | R3, R7, R8 | Worker publica o outbox e consome o evento; resumo diário com inbox; retries, DLQ, reconexão; `GET /api/summaries`; limpeza do outbox | 1 (daily_summaries, summarized_documents) |
| `005-qualidade-e-performance` | O1 | k6 nas condições do baseline; prova de integridade após a carga com 2 APIs e 2 Workers; matriz requisito → teste; auditoria de vulnerabilidades e licenças | |
| `006-entrega` | E1 | README com as 4 seções pedidas, estudo de caso com as métricas, teste em clone limpo | |

Total previsto: 2 migrations (11 no original). 003 e 004 dependem só da 002 e são feitas em sequência.

## 5. Decisões de arquitetura (forma final, registradas em ADRs no passo 000)

Mantidas do original: 4 camadas com inversão de dependência + Worker, Minimal APIs, MediatR 12.5.0, PostgreSQL + EF Core (MongoDB comparado no ADR), reenvio 201/200/409, AES-256-GCM em tabela própria, evento sem dado pessoal, soma única por documento, filas de espera + DLQ, ETag com `xmin`, exclusão lógica, limite por cliente, opções validadas na subida, migration com lock.

Melhoradas a partir dos defeitos achados no código final:

| Tema | Decisão |
|---|---|
| Datas | Gravar `IssuedAt` (UTC) e `IssueDate` (data local do XML). Filtro da listagem e resumo usam `IssueDate` |
| Cifra | `KeyId` gravado com o conteúdo; chaves em `Encryption:Keys` + `ActiveKeyId`. Dado associado passa a ser o id do documento |
| CPF/CNPJ | Value object que normaliza na gravação e no filtro. Proteção do CPF conforme D1 |
| Erros | Um modelo de resultado na Application e um handler global na Api. UF, tamanho de CPF/CNPJ e valor fora do limite respondem 422, nunca 500 |
| Status | Transição única Recebido → Conferido, no domínio. DELETE trata conflito de versão |
| Outbox | O Worker publica: `FOR UPDATE SKIP LOCKED`, lote, publisher confirms, índice parcial nos pendentes, limpeza dos enviados por retenção. A API passa a depender só do PostgreSQL |
| Consumidor | Contrato validado (inválido vai direto para a DLQ), headers preservados ao mudar de fila, esperas configuráveis com fila nomeada em milissegundos |
| Evento | `documentId, type, issueDate, issuerUf, totalAmount`: o mínimo que o resumo usa, sem consulta nem decifra no Worker. Teste fixa a lista |
| Resumo | Conta documentos recebidos, historicamente. Excluir não diminui (comportamento original) |
| Registro | `AddPersistence`, `AddXmlProtection`, `AddMessaging`: cada processo carrega só o que usa |

Regras fiscais (o blueprint traz a tabela completa de caminhos, conferida nos XSDs oficiais no passo 000):

| Tipo | Raiz e namespace | Emitente | Segundo participante gravado | Não extraído |
|---|---|---|---|---|
| NF-e modelo 55 | `nfeProc`, `.../nfe` | `emit` | `dest` (destinatário, opcional) | retirada, entrega, transportador |
| CT-e modelo 57 | `cteProc`, `.../cte` | `emit` (transportador) | `dest` (destinatário da carga, opcional) | remetente, expedidor, recebedor e tomador do frete |
| NFS-e Nacional | `NFSe`, `.../nfse` | `emit` | `toma` (tomador do serviço, opcional) | prestador (`prest`) e intermediário |

Limite da validação: XML bem formado sem DTD, raiz e namespace, formato da chave por tipo, campos obrigatórios e seus formatos. Fora do escopo, e dito no README: XSD, assinatura digital, situação na SEFAZ, dígito verificador, eventos fiscais (422).

## 6. Constitution: princípios e como cada um é verificado

| Princípio | Verificação |
|---|---|
| Specification First; mudança de comportamento começa na spec; nada fora da spec | `/speckit-analyze` e `/speckit-converge`; o PR lista os FR atendidos |
| Test First e rastreabilidade | Override de tasks torna os testes obrigatórios e anteriores ao código. Cada teste declara o requisito (`[Property("Requisito", "FR-012")]`). Um script falha no CI se houver FR sem teste |
| Não alterar teste para fazer passar | O PR lista os testes já existentes que mudaram, cada um com a mudança de spec que justifica |
| Security by Design; dado pessoal fora de log, evento e fila | Testes do contrato do evento e dos logs; política padrão que nega; teste que percorre os endpoints de `/api` e exige escopo |
| Inversão de dependência e separação de responsabilidades | NetArchTest |
| KISS e YAGNI | Constitution Check do plan, com a tabela Complexity Tracking justificando cada exceção |
| Concorrência e integridade | Testes obrigatórios para toda escrita concorrente (seção 8) |
| Versões fixadas | `Directory.Packages.props` com pinagem transitiva, `global.json`, imagens com tag fixa |
| Licenças aprovadas | Teste que compara os pacotes com `docs/dependencias.md` |
| Vulnerabilidades | `NuGetAudit` em modo `all` no build + `dotnet list package --vulnerable` no CI |
| Build sem avisos, formatação | `TreatWarningsAsErrors`, `dotnet format --verify-no-changes` |
| CI obrigatória | Ruleset da main exige o check verde e PR |
| Sem dado pessoal real | Só os exemplos fictícios; CPF/CNPJ de teste em sequência com DV válido |

Licenças aprovadas para pacotes: MIT, Apache-2.0, BSD-2/3-Clause, PostgreSQL License. Ferramentas que rodam como processo separado e não são distribuídas (PostgreSQL, RabbitMQ MPL-2.0, k6 AGPL-3.0) ficam listadas à parte.

## 7. Fluxo por feature (nativo do Spec Kit)

```
/speckit-specify → /speckit-clarify            → Gate 1: você aprova a spec
/speckit-plan → /speckit-checklist (se risco) → /speckit-tasks → /speckit-analyze
                                               → Gate 2: você libera a implementação
/speckit-implement (por fase, execuções limitadas) → /speckit-converge até "Converged"
validação real: build, testes, format, auditoria, CI
/code-review e /simplify (legibilidade, simplicidade, consistência)
PR com requisitos, evidências e métricas       → Gate 3: você revisa e faz o merge
```

A análise do agente não substitui a execução: o PR só abre com a saída real do build, dos testes e do CI. Sem etapas de humanização. Commits com data real, sem reescrever o histórico. Correção de comportamento começa pela spec ou pela instrução; edição manual de código é registrada como intervenção.

## 8. Estratégia de testes

- Unidade (NUnit, FluentAssertions 7.2.2, NSubstitute): domínio, handlers, leitor de XML, cifra, mascaramento
- Integração: API real com `WebApplicationFactory` + PostgreSQL e RabbitMQ (Testcontainers, um por assembly; sem Docker, serviços locais por variável de ambiente). Uma classe por feature
- Arquitetura: camadas, handlers `sealed`, Application sem Npgsql/RabbitMQ/AspNetCore
- Concorrência e integridade: uploads simultâneos da mesma chave (1 linha, 1 evento); dois publicadores do outbox; PATCH e DELETE simultâneos; migração simultânea; mesmo evento duas vezes
- Falha e recuperação: RabbitMQ fora na subida e reiniciado no meio; falha entre gravar e confirmar; contrato inválido; esgotar os retries; reprocessar a DLQ
- Contrato: campos exatos do evento; respostas de cada endpoint no OpenAPI
- Carga (k6): cenários do baseline + conferência `soma dos resumos = documentos recebidos`

## 9. Critérios de conclusão

Por feature: todo FR e critério de aceite com teste passando; `analyze` sem CRITICAL; `converge` em "Converged"; build sem avisos; format limpo; auditoria sem vulnerabilidade; CI verde; métricas e intervenções registradas; os três gates cumpridos.

Do projeto: R1 a R9, O1, O2 e E1 atendidos na matriz; clone limpo roda com e sem Docker seguindo só o README; k6 dentro dos limites; estudo de caso publicado com os dados brutos.

## 10. Medição e comparação

Fontes verificadas: as transcrições do Claude Code gravam tokens, modelo, horário e branch por mensagem; git e GitHub dão commits, PRs e CI.

- `tools/metricas` (script pequeno, versionado) soma por branch: tokens, tempo ativo do agente, tempo entre a parada do agente e a resposta humana. Custo sai como "equivalente em API", calculado dos tokens
- `docs/estudo-de-caso/intervencoes.md`: cada intervenção humana (o quê, por quê, se virou mudança de spec, instrução ou edição manual)
- `docs/estudo-de-caso/prompts.md`: prompts relevantes de cada comando
- Por feature: commits, testes, falhas pegas pela validação, tarefas acrescentadas pelo converge, retrabalho (commits `fix`/`refactor`, ADR alterado)

Baseline medido do `desafio-dotnet`: 87 commits (74 + 13 merges), 13 PRs, 11 migrations, 16 ADRs (3 alterados depois), 99 testes, 2.026 linhas em `src` e 1.380 em `tests`, 2 `fix` + 1 `refactor` + 2 retrabalhos, k6 p95 (envio 13 ms, listagem 69 ms, detalhe 9 ms, resumo 8 ms, XML 5 ms; 20 VUs, 30 s, Release, ~100 mil documentos). Tempo e tokens do baseline: não medidos; no passo 000 verifico se as transcrições antigas permitem recuperar parte, e o que não der fica "não medido".

Ressalvas escritas no estudo: o segundo projeto herda o conhecimento do primeiro; o escopo é maior (melhorias marcadas no ROADMAP como "além do original"), então a comparação de esforço separa os dois grupos; k6 na mesma máquina, com os mesmos cenários e volume.

## 11. Referências que influenciaram decisões

| Referência | O que entrou | O que ficou de fora |
|---|---|---|
| Spec Kit v1.4.5 (docs) | fluxo, overrides de template, ROADMAP, dono único de contrato, implement em execuções limitadas | extensões da comunidade |
| MS Learn, lab 13 | princípios específicos e verificáveis; documentos de origem passados à constitution | |
| mnriem (demos .NET) | seções "Technology Constraints" e "Quality Gates"; registrar os prompts | |
| iammukeshm | Spec Kit custou 5x e gerou 6,5 mil palavras: medir custo e manter specs enxutas | |
| people-spec-service | Contraexemplo: o plano cita testes que não existem e não há CI. Daí a regra FR → teste no CI | |
| mengxie/orderflow | outbox com `SKIP LOCKED`, índice parcial e retenção; `Directory.Build.props`; formato do CI; health live/ready | Dapper, sem mediador, quorum queue, OpenTelemetry |
| jasontaylordev/CleanArchitecture | versões centralizadas com pinagem transitiva; fixture única de testes | Aspire, Respawn, descoberta de endpoints por reflexão |
| kgrzybek/modular-monolith | regras do NetArchTest; todo endpoint declara autorização; espera com polling nos testes | módulos, Quartz, event sourcing |
| dotnet/eShop | organização das Minimal APIs. Contraexemplos: consumidor que sempre confirma, `ValidateAudience=false` | versionamento de API, Identity |

## 12. Decisões para aprovar (a aprovação do plano adota as recomendadas)

- **D1 Proteção do CPF.** Recomendado: fora do XML cifrado, o banco guarda só o HMAC-SHA256 (busca exata e unicidade) e a forma mascarada; CNPJ fica em claro. Vale para emitente, destinatário e para a chave de acesso de documento emitido por pessoa física. CPF inteiro só no detalhe, lido do XML. Custo: uma segunda chave na configuração (`IndexKey`) e colunas de hash. Alternativa: manter como no original (em claro, mascarado só na API)
- **D2 Escopo `documents:xml`** para o download. Recomendado: sim
- **D3 Blueprint** em `docs/arquitetura.md` + `ROADMAP.md` + override do plan. Alternativa: tudo dentro da constitution (fica longa e mistura regra com desenho)
- **D4 Merge.** Recomendado: eu abro o PR e você faz o merge no GitHub, como registro do gate humano
- **D5 Modelos fiscais.** Recomendado: só NF-e 55 e CT-e 57; NFC-e (65) e CT-e OS (67) respondem 422. Alternativa: aceitar a 65, que tem o mesmo leiaute
- **D6 Idioma.** Artefatos em português, com override dos templates

## 13. Primeiros passos após a aprovação

1. Atualizar a memória do projeto com estas decisões
2. Criar `~/workspaces/desafio-dotnet-sdd`, instalar `specify-cli` v1.4.5, `specify init --here --integration claude` com as extensões `git` e `agent-context`, conferir o que foi gerado (inclusive os hooks em `.claude/settings.json`), primeiro commit, repo público e ruleset
3. Copiar este plano para o repo como base do `ROADMAP.md`
4. Você abre o Claude Code na pasta nova (as transcrições ficam separadas, o que limpa a medição) e seguimos no passo 000: constitution, blueprint, ADRs
