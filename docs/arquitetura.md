# Arquitetura

Decisões que valem para o sistema inteiro e que mais de uma feature usa. O que o sistema precisa fazer está em `docs/desafio.md`, e o motivo de cada decisão está no ADR citado.

O detalhe de cada fatia fica no plano da feature que a implementa: tabelas, colunas, tipos, índices, interfaces, chaves de configuração, nomes de filas e migrations. O plano segue as regras daqui. Se precisar contrariar uma delas ou decidir algo que afeta outra feature, registra como descoberta e propõe um ADR, e este arquivo muda no mesmo PR.

## Visão geral

```
            HTTP + JWT                         AMQP
cliente ──────────────▶ Api ──┐        ┌──▶ RabbitMQ ──▶ Worker (consumidor)
                              │        │                    │
                              ▼        │                    ▼
                         PostgreSQL ◀──┴── Worker (outbox) ─┘
```

| Processo | Faz | Depende de |
|---|---|---|
| Api | recebe, lista, detalha, altera e exclui documentos; consulta o resumo | PostgreSQL |
| Worker | publica os eventos, consome o evento, monta o resumo | PostgreSQL, RabbitMQ |

A API não fala com o RabbitMQ. O documento e o evento são gravados juntos no PostgreSQL, e o Worker publica depois (ADR 9).

## Stack

| Item | Escolha | ADR |
|---|---|---|
| Runtime | .NET 10, SDK fixado no `global.json` | 21 |
| API | ASP.NET Core Minimal APIs, OpenAPI nativo, Scalar em desenvolvimento | 3 |
| Casos de uso | MediatR 12.5.0 | 5 |
| Banco | PostgreSQL 17 com EF Core e Npgsql | 4 |
| Mensageria | RabbitMQ 4 com RabbitMQ.Client 7 | 9, 12 |
| Testes | NUnit, FluentAssertions 7.2.2, NSubstitute, Testcontainers, NetArchTest | 21 |
| Carga | k6 | |

Versões exatas e licenças em `docs/dependencias.md`, que nasce na 001 (ADR 21).

## Camadas

```
src/
  FiscalDocuments.Domain/
  FiscalDocuments.Application/
  FiscalDocuments.Infrastructure/
  FiscalDocuments.Api/
  FiscalDocuments.Worker/            (nasce na 004)
tests/
  FiscalDocuments.UnitTests/
  FiscalDocuments.IntegrationTests/
  FiscalDocuments.ArchitectureTests/
  FiscalDocuments.LoadSeed/          (massa inicial da carga, nasce na 005)
  load/                              (k6, nasce na 005)
FiscalDocuments.slnx
global.json                          (SDK fixado)
Directory.Build.props                (avisos como erro, auditoria de pacotes)
Directory.Packages.props             (versões centrais, com pinagem transitiva)
docker-compose.yml                   (PostgreSQL e RabbitMQ locais, sem a API)
docs/dependencias.md                 (pacotes, versões e licenças aprovadas)
tools/rastreabilidade.cs             (todo FR tem evidência)
```

| Projeto | Contém | Referencia |
|---|---|---|
| Domain | entidades, value objects, regras do documento | nada |
| Application | casos de uso, portas de que precisa, modelo de resultado | Domain |
| Infrastructure | implementação das portas: banco, leitura de XML, cifra, HMAC, RabbitMQ | Application, Domain |
| Api | endpoints, autenticação, tradução de resultado para HTTP | Application, Infrastructure (só para registrar os serviços) |
| Worker | serviços em segundo plano | Application, Infrastructure (só para registrar os serviços) |

Regras conferidas por NetArchTest (O2): a coluna "Referencia" acima; Domain sem pacote externo; Application sem ASP.NET Core, EF Core, Npgsql e RabbitMQ; Api e Worker sem referência entre si. Cada processo registra só o que usa: a Api não registra o RabbitMQ.

Cada recurso da Api é um grupo de endpoints que implementa `IEndpointGroup` e se registra na injeção de dependência. O `Program` mapeia todos sob `/api`, e cada endpoint declara o escopo que exige com `RequireScope`. É por esse ponto que os testes registram endpoints de prova que existem só neles.

## Dados guardados

O que o sistema guarda e como cada dado é protegido. Tabelas, colunas, tipos e índices ficam no plano da feature.

| Dado | Onde | Proteção | Feature |
|---|---|---|---|
| tipo, número, série, UF do emitente, valor, status | documento | em claro | 002 |
| instante da emissão (UTC) e data local da emissão | documento | em claro (ADR 15) | 002 |
| chave de acesso | documento | HMAC para busca e unicidade; exibição em claro ou mascarada (ADR 8) | 002 |
| CPF/CNPJ do emitente e do segundo participante | documento | HMAC para busca; CNPJ em claro, CPF mascarado (ADR 8) | 002 |
| SHA-256 do arquivo recebido | documento | em claro (ADR 6) | 002 |
| recebido em | documento | em claro (ADR 14) | 002 |
| alterado em, excluído em, versão | documento | em claro (ADR 14) | 003 |
| XML recebido | separado do documento | AES-256-GCM com `KeyId` (ADR 7) | 002 |
| evento a publicar | outbox, na mesma transação do documento | sem dado pessoal (ADR 9, ADR 10) | 002 |
| resumo por dia, tipo e UF do emitente | resumo | sem dado pessoal (ADR 11) | 004 |
| documentos já somados | inbox do resumo | só o id (ADR 11) | 004 |

Ficam só dentro do XML cifrado: nomes, endereços, itens, o CPF inteiro e a chave inteira quando ela contém CPF.

Limites de valor: um documento vale até 15 dígitos inteiros e 2 decimais (NFS-e; NF-e e CT-e vão até 13). O total do resumo DEVE caber na soma de qualquer volume que a API aceite num dia, sem estourar.

## Contrato público

Todos os endpoints de `/api` exigem JWT e declaram o escopo (ADR 13). Erros em ProblemDetails (ADR 16). Parâmetros, corpos e exemplos ficam na spec da feature.

| Método e rota | Escopo | Sucesso | Feature |
|---|---|---|---|
| `POST /api/documents` | `documents:write` | 201 com `Location`; 200 no reenvio idêntico (ADR 6) | 002 |
| `GET /api/documents` | `documents:read` | 200, paginado, sem excluídos | 003 |
| `GET /api/documents/{id}` | `documents:read` | 200 com `ETag` | 003 |
| `GET /api/documents/{id}/xml` | `documents:xml` | 200 `application/xml`, arquivo `<id>.xml` | 003 |
| `PATCH /api/documents/{id}` | `documents:write` | 200 com `ETag` novo (ADR 14) | 003 |
| `DELETE /api/documents/{id}` | `documents:delete` | 204, inclusive se já excluído (ADR 14) | 003 |
| `GET /api/summaries` | `documents:read` | 200 | 004 |
| `GET /health/live`, `GET /health/ready` | anônimo | 200 ou 503 (ADR 20) | 001, 004 |
| `GET /openapi/v1.json`, `/scalar` | anônimo, só em desenvolvimento | | 001 |

O `Location` do 201 aponta para `GET /api/documents/{id}`, que nasce na 003. A 002 confere o valor do header.

Endpoint com parâmetros de consulta recusa um nome fora do contrato com 400 `consulta.parametro_desconhecido`, sem repetir o nome nem o valor (ADR 22). O envio aceita só `multipart/form-data`; qualquer outro tipo de conteúdo responde 415.

JSON em `camelCase`. Tipos e status no contrato em inglês: `Nfe`, `Cte`, `Nfse`; `Received`, `Reviewed`.

## Evento

`DocumentReceived`, publicado uma vez por documento gravado (ADR 9). Campos exatos:

| Campo | Conteúdo |
|---|---|
| `documentId` | id do documento |
| `type` | `Nfe`, `Cte` ou `Nfse` |
| `issueDate` | data local da emissão, `yyyy-MM-dd` |
| `issuerUf` | UF do emitente |
| `totalAmount` | valor do documento |

Nenhum outro campo (ADR 10). Propriedades AMQP: `message-id` único por mensagem, `type` = `DocumentReceived`, `content-type` = `application/json`, entrega persistente.

Garantia: entrega pelo menos uma vez, com efeito único no resumo. Toda publicação, inclusive a cópia para espera ou para a fila de erro, é `mandatory` e só conta como feita com a confirmação do broker e sem retorno por falta de rota (ADR 9, ADR 12).

## Segurança

| Tema | Regra | ADR |
|---|---|---|
| Autenticação | JWT; política padrão que nega | 13 |
| Autorização | quatro escopos; todo endpoint de `/api` declara o seu | 13 |
| XML guardado | AES-256-GCM, nonce aleatório, `KeyId`, id do documento como dado associado | 7 |
| CPF no banco | só HMAC e forma mascarada, inclusive dentro da chave de acesso | 8 |
| CPF nas respostas | listagem e detalhe mostram CPF e chave mascarados; o CPF inteiro sai só no XML, com `documents:xml` | 8, 13 |
| Evento e filas | sem campo que possa trazer CPF, nome ou endereço; mensagem fora do contrato vai para a fila de erro sem o corpo | 10, 12 |
| Logs | nunca XML, chave de acesso, CPF, CNPJ, nome ou corpo de mensagem; só ids, caso de uso, duração e `sub` | 13 |
| Leitura de XML | sem DTD, sem resolução externa, tamanho conferido antes de ler | 19 |
| Limite de envio | por `sub` | 17 |
| Segredos | chaves de cifra e de HMAC nunca no repositório; os testes geram as suas | 7, 8 |
| Ambiente local | usuário e senha padrão das imagens do PostgreSQL e do RabbitMQ podem ficar no `appsettings.Development.json` e no `docker-compose.yml`: valem só para contêineres descartáveis na máquina de quem roda. O compose não roda a API e não precisa das chaves | 18 |
| Dados de exemplo | só fictícios; CPF e CNPJ de teste com dígito verificador válido | |

Um teste de integração captura os logs de um fluxo completo e falha se aparecer o CPF ou o CNPJ do XML enviado.

## Regras fiscais

Leiautes aceitos e limite da validação no ADR 19. XPaths relativos à raiz, no namespace de cada leiaute. Campo marcado "opcional" pode faltar. Os demais faltando ou fora do formato respondem 422.

### NF-e modelo 55

Raiz `nfeProc`, namespace `http://www.portalfiscal.inf.br/nfe`.

| Campo | XPath | Formato |
|---|---|---|
| chave | `NFe/infNFe/@Id` | `NFe` + chave NF-e/CT-e (abaixo) |
| modelo | `NFe/infNFe/ide/mod` | `55`; `65` ou outro responde 422 |
| série | `NFe/infNFe/ide/serie` | `0` a `999`, sem zero à esquerda |
| número | `NFe/infNFe/ide/nNF` | `[1-9][0-9]{0,8}` |
| emissão | `NFe/infNFe/ide/dhEmi` | data e hora (abaixo) |
| emitente | `NFe/infNFe/emit/CNPJ` ou `emit/CPF` | CPF/CNPJ (abaixo) |
| UF do emitente | `NFe/infNFe/emit/enderEmit/UF` | uma das 27 UFs |
| destinatário, opcional | `NFe/infNFe/dest/CNPJ`, `dest/CPF` ou `dest/idEstrangeiro` | CPF/CNPJ; `idEstrangeiro` grava sem documento |
| valor | `NFe/infNFe/total/ICMSTot/vNF` | valor (abaixo), até 13 inteiros |

Não extraídos: nomes, endereços, `retirada`, `entrega`, `transp`, `autXML`, `avulsa`, itens e pagamento.

### CT-e modelo 57

Raiz `cteProc`, namespace `http://www.portalfiscal.inf.br/cte`.

| Campo | XPath | Formato |
|---|---|---|
| chave | `CTe/infCte/@Id` | `CTe` + chave NF-e/CT-e |
| modelo | `CTe/infCte/ide/mod` | `57` |
| série | `CTe/infCte/ide/serie` | `0` a `999` |
| número | `CTe/infCte/ide/nCT` | `[1-9][0-9]{0,8}` |
| emissão | `CTe/infCte/ide/dhEmi` | data e hora |
| emitente (transportador) | `CTe/infCte/emit/CNPJ` ou `emit/CPF` | CPF/CNPJ |
| UF do emitente | `CTe/infCte/emit/enderEmit/UF` | 27 UFs |
| destinatário da carga, opcional | `CTe/infCte/dest/CNPJ` ou `dest/CPF` | CPF/CNPJ; CNPJ só com zeros (estrangeiro) grava sem documento |
| valor | `CTe/infCte/vPrest/vTPrest` | valor, até 13 inteiros |

Não extraídos: nomes, endereços, remetente (`rem`), expedidor (`exped`), recebedor (`receb`), tomador do frete (`ide/toma3`, `ide/toma4`). O CT-e OS (modelo 67) tem outra raiz e responde 422.

### NFS-e do padrão nacional

Raiz `NFSe`, namespace `http://www.sped.fazenda.gov.br/nfse`. Não tem modelo.

| Campo | XPath | Formato |
|---|---|---|
| chave | `infNFSe/@Id` | `NFS` + chave NFS-e (abaixo) |
| série | `infNFSe/DPS/infDPS/serie` | até 5 dígitos |
| número | `infNFSe/nNFSe` | `[1-9][0-9]{0,12}` |
| emissão | `infNFSe/dhProc` | data e hora. É a emissão da NFS-e; `infDPS/dhEmi` é a emissão da DPS, pode cair em outro dia e não é usada |
| emitente | `infNFSe/emit/CNPJ` ou `emit/CPF` | CPF/CNPJ |
| UF do emitente | `infNFSe/emit/enderNac/UF` | 27 UFs |
| tomador, opcional | `infNFSe/DPS/infDPS/toma/CNPJ`, `toma/CPF`, `toma/NIF` ou `toma/cNaoNIF` | CPF/CNPJ; `NIF` e `cNaoNIF` gravam sem documento |
| valor | `infNFSe/DPS/infDPS/valores/vServPrest/vServ` | valor, até 15 inteiros |

O emitente é `emit` mesmo quando a DPS foi emitida pelo tomador ou pelo intermediário (`infDPS/tpEmit` 2 ou 3). Não extraídos: nomes, endereços, prestador (`prest`), intermediário (`interm`), valor líquido (`infNFSe/valores/vLiq`), totais de IBS/CBS. A UF do tomador não existe no leiaute; se uma spec precisar dela, sai dos 2 primeiros dígitos de `toma/end/endNac/cMun`.

### Formatos comuns

| Formato | Regra |
|---|---|
| CNPJ | `[A-Z0-9]{12}[0-9]{2}`, aceita o CNPJ alfanumérico; letras maiúsculas |
| CPF | `[0-9]{11}` |
| chave NF-e/CT-e | 44 posições, `[0-9]{6}[A-Z0-9]{12}[0-9]{26}` |
| chave NFS-e | 50 posições, `[0-9]{9}[A-Z0-9]{14}[0-9]{27}` |
| data e hora | `AAAA-MM-DDThh:mm:ss` com fuso `±hh:00` obrigatório, sem `Z` e sem fração. O instante vai para UTC; a data local é a data como escrita (ADR 15) |
| valor | `0`, `0\.[0-9]{2}` ou `[1-9][0-9]{0,n}(\.[0-9]{2})?`, com `n` = 12 na NF-e e no CT-e e 14 na NFS-e |

Os dígitos verificadores não são conferidos (ADR 19).

### CPF dentro da chave

A decisão de mascarar olha a própria chave, porque ela pode divergir do emitente (ADR 19).

| Tipo | Posições do documento | Mascara quando | Posições mascaradas |
|---|---|---|---|
| NF-e, CT-e | 7 a 20 | o emitente é `emit/CPF`, ou as posições 7 a 9 são `000` | 7 a 20 |
| NFS-e | 10 a 23 | a posição 9 vale `1` (CPF) | 10 a 23 |

A chave mascarada troca essas posições por `*`. A regra mascara também CNPJs que começam com `000`: esconder a mais não expõe nada.

### XMLs de exemplo

Fictícios, um por tipo, em `docs/exemplos/`, criados na 002 a partir desta seção. Cada um tem chave com composição e dígito verificador corretos e CPF/CNPJ com dígito verificador válido. Ao menos um tem participante pessoa física, e a NFS-e tem `dhProc` num dia diferente do `dhEmi` da DPS.

## Erros

| Situação | Status |
|---|---|
| sem token ou token inválido | 401 |
| sem o escopo | 403 |
| parâmetro ou corpo mal formado | 400, com `errors` por campo |
| documento não existe | 404 |
| documento excluído (detalhe, XML, alteração) | 410 |
| mesma chave com conteúdo diferente, ou chave de documento excluído | 409 |
| `If-Match` com versão antiga | 412 |
| arquivo maior que 1 MiB | 413 |
| envio sem `multipart/form-data` | 415 |
| XML inválido, modelo não aceito, campo fora do formato, transição inválida | 422 |
| `PATCH` sem `If-Match` | 428 |
| acima do limite de envios | 429, com `Retry-After` |
| erro inesperado | 500, sem detalhe interno |

Todos em ProblemDetails, inclusive os que o ASP.NET Core gera sozinho. Ficam de fora só as rejeições que o Kestrel faz antes do pipeline (ADR 16). O limite de 1 MiB vale para o arquivo e é conferido pela aplicação; o limite do corpo no servidor tem folga para o envelope.

## Concorrência e integridade

Cada caso tem teste de integração obrigatório, na feature indicada.

| Caso | Garantia | Feature |
|---|---|---|
| dois envios simultâneos da mesma chave | uma linha, um evento (ADR 6) | 002 |
| `PATCH` com `PATCH` | um deles recebe 412 (ADR 14) | 003 |
| `PATCH` com `DELETE` | o `PATCH` com versão anterior à exclusão recebe 412 ou 410 (ADR 14) | 003 |
| API e Worker migrando juntos | cada migration aplicada uma vez (ADR 4) | 001, 004 |
| dois Workers publicando | cada evento publicado por um só (ADR 9) | 004 |
| mesmo evento duas vezes, inclusive vindo da fila de erro | soma uma vez (ADR 11) | 004 |
| eventos simultâneos do mesmo dia | nenhuma soma perdida (ADR 11) | 004 |
| falha entre a soma e a confirmação | a mensagem volta e não soma de novo (ADR 11) | 004 |
| falha entre publicar a cópia e confirmar a original | a mensagem chega duas vezes e soma uma (ADR 12) | 004 |

## Limites de desempenho

Medidos na 005: API em Release, PostgreSQL e RabbitMQ no Docker na mesma máquina, cerca de 100 mil documentos no banco, 20 usuários virtuais por 30 segundos por cenário, cada usuário com um `sub` próprio para o limite de envios não interferir.

| Endpoint | Limite do p95 |
|---|---|
| Envio | 100 ms |
| Listagem | 200 ms |
| Detalhe | 50 ms |
| Resumo | 50 ms |
| Download do XML | 50 ms |

O k6 falha se um p95 passar do limite ou se a taxa de erro passar de 1%.

Prova de integridade: com 2 APIs e 2 Workers, os documentos enviados pela API durante a carga entram todos no resumo, cada um uma vez. A massa inicial é carregada pelo caso de uso de envio, e cada usuário virtual do k6 usa sempre a mesma das duas APIs (`specs/005-qualidade-e-performance/plan.md` e `contracts/carga.md`).

## Testes

| Projeto | Cobre |
|---|---|
| `FiscalDocuments.UnitTests` | domínio, casos de uso, leitura de XML, cifra, HMAC, mascaramento |
| `FiscalDocuments.IntegrationTests` | API e Worker reais com PostgreSQL e RabbitMQ por Testcontainers, ou locais por variável de ambiente sem Docker |
| `FiscalDocuments.ArchitectureTests` | regras da seção Camadas |
| `FiscalDocuments.LoadSeed` | semeia a massa inicial da carga pelo caso de uso de envio; só Application e Infrastructure |
| `tests/load` | k6 |

A regra de rastreabilidade está na constitution, princípio II. O identificador de um requisito é `NNN/FR-xxx`, com o número da feature.
