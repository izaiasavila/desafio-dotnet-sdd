# Pesquisa: Qualidade e performance

Decisões da Phase 0. Cada uma diz o que foi escolhido, por quê e o que foi descartado. Nenhuma dúvida ficou aberta; o que só a execução confirma está marcado como "confirmar" e vira a primeira tarefa da história que depende dele.

## R1. Ferramenta de carga e pacotes

**Decisão**: k6, como a arquitetura prevê, pela imagem `grafana/k6:1.4.2` (já baixada na máquina de desenvolvimento) ou pelo binário `k6` quando estiver instalado. Nenhum pacote NuGet novo.

**Por quê**: o enunciado aceita k6 (O1), a arquitetura o escolheu e a constitution já reconhece o comentário `Requisito:` nos scripts dele. Os limites do p95 e do erro viram `thresholds`, que fazem o k6 sair com código diferente de zero.

**Descartado**: NBomber (um projeto .NET a mais, sem ganho); `wrk` e `ab` (não têm cenários nem limites por cenário).

## R2. Como carregar a massa inicial

**Decisão**: um projeto de apoio, `tests/FiscalDocuments.LoadSeed`, que monta o mesmo contêiner de serviços da API (`AddApplication`, `AddPersistence`, `AddDocumentProtection`) e envia os documentos pelo `ReceiveDocumentCommand`, com 8 envios em paralelo. Os XMLs vêm dos construtores `NfeSample`, `CteSample` e `NfseSample` de `tests/Shared/XmlSamples.cs`, com emitentes e destinatários gerados de uma semente fixa. Depois do último envio, o projeto marca todos os eventos do outbox como enviados com um único `UPDATE`.

**Por quê**: o caso de uso real cifra com a chave do ambiente (então o download funciona), calcula os HMACs de busca, mascara o CPF e grava documento, conteúdo e evento na mesma transação. Um gerador de linhas por SQL repetiria tudo isso e podia divergir do código de verdade. Marcar o outbox como enviado cumpre a regra "sem evento pendente" da massa, e a massa não passa pelo Worker.

**Descartado**: `COPY` de linhas geradas (rápido, mas precisaria cifrar e calcular HMAC por fora e deixaria de testar o caminho real); `pg_dump` versionado (arquivo de mais de 100 MB com chaves embutidas no conteúdo cifrado); enviar a massa pela API com o k6 (passa pelo limite de envios de 100 por minuto por cliente e levaria horas).

**Ritmo esperado**: de 3 a 6 minutos para 100 mil documentos (confirmar na primeira execução e registrar na evidência). Se passar de 10 minutos, o paralelismo sobe antes de qualquer mudança de método.

## R3. Dados da massa

**Decisão**: 100.000 documentos, 70% NF-e, 20% CT-e e 10% NFS-e, 12 UFs, 6.000 emitentes (metade CNPJ e metade CPF) e destinatários com CPF e com CNPJ, emissões entre 2026-04-01 e 2026-04-30, valores de 10,00 a 9.999,99. A semente é uma constante em `MassGenerator`: a mesma semente gera a mesma massa. Os CPFs e CNPJs são fictícios, com dígito verificador válido, pelos auxiliares `CheckDigits` do projeto de testes.

**Por quê**: cobre os três tipos, mais de 10 UFs e 30 dias (FR-004), e dá aos filtros da listagem (`type`, `issuerUf`, período, `issuer`) seletividades diferentes. O dia dos envios da carga, 2027-01-15, não existe na massa (FR-006).

**Descartado**: CNPJs e CPFs aleatórios sem dígito verificador (passam, porque a 002 não confere o dígito, mas a massa pareceria dado real malformado); datas até hoje (a data de hoje de quem roda mudaria a massa).

## R4. Como a carga alcança as duas APIs

**Decisão**: duas APIs em Release nas portas 5081 e 5082, cada uma com o Worker ao lado nas portas de saúde 5091 e 5092, e o usuário virtual de número `n` (`__VU`) usa sempre a API `n % 2`. Sem balanceador.

**Por quê**: o limite de envios é por instância (ADR 17), então cada usuário preso a uma instância se comporta como em produção atrás de um balanceador com afinidade, e metade dos usuários fica em cada uma (FR-005). Um balanceador (nginx, por exemplo) é um processo a mais para configurar e mediria o balanceador junto.

**Descartado**: sorteio da API a cada pedido (o limite passaria a depender da sorte e do número de instâncias); um contêiner por API (o enunciado e a arquitetura medem a API compilada em Release, e um contêiner mudaria as condições).

## R5. Como as APIs sobem na carga

**Decisão**: `dotnet build -c Release` uma vez e depois `dotnet bin/Release/net10.0/FiscalDocuments.Api.dll` e o mesmo para o Worker, em segundo plano, com as variáveis de ambiente do ambiente de carga. O ambiente da ASP.NET é `Development`, porque fora dele a API exige um provedor de identidade (`Authority`, ADR 13). A compilação é Release, que é o que a arquitetura pede.

**Por quê**: duas APIs com `dotnet run` disputariam a compilação. O ambiente `Development` só liga a tela de navegação e a descrição da API, sem efeito nas consultas medidas.

**Confirmar**: que a carga em `Development` não liga nenhum log de comando do EF no nível de informação que mude o p95. Se ligar, o nível de log sai por variável de ambiente.

## R6. Tokens e chave de assinatura

**Decisão**: o `rodar.sh` gera uma chave de assinatura aleatória de 32 bytes por execução e a entrega às APIs pelas variáveis `Authentication__Schemes__Bearer__SigningKeys__0__Issuer`, `__Value` e `__Length`, que é o formato que o `dotnet user-jwts` grava no `user-secrets`. O k6 recebe a mesma chave por variável de ambiente e monta o JWT HS256 de cada usuário virtual com `k6/crypto`, com `sub` próprio (`vu-1` a `vu-20`), `iss` `dotnet-user-jwts`, `aud` `http://localhost:5080` (a audiência de desenvolvimento) e os escopos `documents:read`, `documents:write` e `documents:xml`.

**Por quê**: a chave existe só na memória do processo e nas variáveis da execução, nunca em arquivo do repositório nem em `user-secrets` (FR-009). O token é recriado a cada execução.

**Confirmar**: que o ASP.NET aceita a chave pelas variáveis de ambiente, sem passar pelo `user-secrets`. Plano B, se não aceitar: o `LoadSeed` passa a gerar os tokens com `JsonWebTokenHandler` e os grava num arquivo de permissão 600 na pasta temporária da execução, apagada no fim.

**Descartado**: `dotnet user-jwts create` (grava a chave no `user-secrets` da pessoa e muda o ambiente de desenvolvimento); um token único para os 20 usuários (quebraria a regra do `sub` próprio e juntaria os 20 no mesmo limite de envios).

## R7. Os cinco cenários

**Decisão**: um script, `tests/load/cenarios.js`, com cinco cenários do k6 em sequência (`startTime` escalonado: 0 s, 40 s, 80 s, 120 s e 160 s, deixando 10 s de folga entre eles), cada um com 20 usuários virtuais e `executor: constant-vus` por 30 s. Cada cenário tem seus `thresholds` por tag: o p95 do limite da arquitetura e a taxa de erro de 1%. O cenário só passa a contar o erro pelo status esperado: 201 no envio e 200 nos demais (decisão do clarify).

- **Envio**: cada pedido manda um NF-e novo (chave, número e emissão em 2027-01-15 únicos por usuário e iteração), `sleep(1)` entre um e outro, ou seja, no máximo 60 por minuto por usuário, abaixo do limite de 100.
- **Listagem**: sorteia entre quatro filtros da massa (`type` e `issuerUf`; período de 7 dias; `issuer` de um emitente existente; `issueDateFrom` com `pageSize=50`), sem pausa.
- **Detalhe e download**: usam identificadores sorteados de uma lista lida no `setup()` (a primeira página de 100 itens de cada um dos primeiros 20 dias), sem pausa.
- **Resumo**: sorteia um dia da massa, com e sem `issuerUf`, sem pausa.

**Por quê**: um comando só, com os cenários separados no tempo, mede um limite por cenário sem que um perturbe o outro (FR-001, FR-002). A ordem é a da tabela da arquitetura: envio, listagem, detalhe, resumo e download. O envio vem primeiro, então os Workers processam os eventos enquanto os outros quatro cenários leem, o que também mede a leitura com o consumo em andamento.

**Confirmar**: o tamanho da página lida no `setup()` e se o p95 do `setup()` não conta nos cenários (as métricas do `setup()` ficam fora dos `thresholds` por tag).

## R8. Prova de integridade

**Decisão**: depois do k6 principal, três conferências, nesta ordem:

1. `tests/load/integridade.js` (k6, com `Requisito: 005/FR-011`) lê, do arquivo de resultado do cenário de envio, a quantidade de 201 e a soma dos valores em centavos, e consulta `GET /api/summaries?date=2027-01-15` na API 1 até a contagem e o total baterem ou até 120 s. Falha com a diferença.
2. O `rodar.sh` consulta o banco por `psql` no contêiner do PostgreSQL: `outbox_messages` sem `sent_at` deve ser zero.
3. O `rodar.sh` consulta a API de gerenciamento do RabbitMQ (`/api/queues/carga/...`) e exige zero mensagens em `carga.summary.error` e em `carga.summary.rejected`.

**Por quê**: o resumo do dia dos envios é o único que só os envios da carga alimentam, então a comparação é exata (FR-011). Cada conferência tem causa própria no relatório (FR-013).

**Descartado**: comparar `COUNT(*)` do banco com `summarized_documents` (provaria o banco, e não o que a API entrega); esperar um tempo fixo (lento no caso bom e curto no caso ruim).

## R9. Ambiente próprio da carga

**Decisão**: o `rodar.sh` usa o PostgreSQL e o RabbitMQ do Compose já no ar, mas com o banco `fiscal_documents_carga` e o vhost `carga`, e o prefixo de mensageria `carga`. No início ele apaga e recria os dois (`DROP DATABASE ... WITH (FORCE)`; `rabbitmqctl delete_vhost carga` e `add_vhost carga` com permissão para o `guest`), e no fim apaga de novo. Ele nunca toca em `fiscal_documents` nem no vhost `/`.

**Por quê**: FR-008. Reaproveitar o Compose evita um segundo par de serviços e as portas ficam as de sempre; o isolamento está no nome do banco e do vhost.

**Descartado**: subir contêineres novos só para a carga (portas e volumes a mais, e o README ficaria com dois caminhos).

## R10. Evidência da carga e descrição da máquina

**Decisão**: o `rodar.sh` grava em `specs/005-qualidade-e-performance/evidencias/carga.txt`: a descrição da máquina (sistema, arquitetura, modelo do processador, número de núcleos, memória, versões do .NET, do Docker e do k6), a duração da massa, e, por cenário, o p95, a taxa de erro e `aprovado` ou `reprovado`, seguidos do resultado das três conferências de integridade. Nenhuma linha traz nome de usuário, nome da máquina, chave nem token; no fim o script varre o arquivo e falha se achar o nome do usuário do sistema, o nome da máquina ou o prefixo `eyJ`.

**Por quê**: FR-010 e SC-007. A evidência é a saída real, só reformatada em colunas.

**Descartado**: guardar o JSON inteiro do k6 (traz os tokens nas métricas de URL e cabeçalhos se o k6 for chamado com saída detalhada).

## R11. Matriz requisito → prova

**Decisão**: `tools/rastreabilidade.cs` ganha duas coisas. A primeira é guardar, para cada requisito, as provas (teste: arquivo e nome do método; carga: o script; verificação: o comando). A segunda é a opção `--matriz`, que escreve `docs/matriz-requisitos.md`, e a conferência no modo normal: se o arquivo existe e difere do gerado, a auditoria falha com a instrução "rode `dotnet run tools/rastreabilidade.cs -- --matriz`". O arquivo não traz data, e a ordem é a ordinal do identificador, para dar o mesmo resultado em qualquer máquina.

O nome do método de um `[Property("Requisito", ...)]` é o da primeira declaração `(public|private|internal) ... Nome(` depois do atributo; se a próxima declaração for uma classe, vale o nome da classe.

**Por quê**: FR-022 e FR-023 sem script novo. Reaproveita as marcações que a constitution já impõe.

**Descartado**: gerar a matriz por reflexão sobre os assemblies (exigiria compilar antes e não leria os scripts de carga); um segundo formato com colunas por feature (a tabela única, ordenada por requisito, é mais fácil de revisar em PR).

## R12. Como o envio passa a recusar o tipo de mídia

**Decisão**: o `ReceiveAsync` confere `MediaTypeHeaderValue.TryParse(request.ContentType, out var media)` e `media.MediaType.Equals("multipart/form-data", OrdinalIgnoreCase)`, em vez de `HasFormContentType`. Fora disso, 415 `envio.nao_multipart`, antes de ler o corpo e antes da conferência do tamanho. Os parâmetros (`boundary`, `charset`) não entram na comparação.

**Por quê**: `HasFormContentType` aceita `application/x-www-form-urlencoded`, que cai no 400 `envio.arquivo_ausente`. O contrato da 002 diz 415 para tudo que não é multipart.

**Descartado**: um middleware de tipo de mídia para a API inteira (os outros endpoints têm corpo JSON ou nenhum, e a regra é só do envio).

## R13. OpenAPI do envio

**Decisão**: um `IOpenApiOperationTransformer`, `UploadOperationTransformer`, ativado por uma marca nos metadados do endpoint (como `ReturnsETag`). Ele escreve o `requestBody` `multipart/form-data` com um esquema de objeto com a propriedade obrigatória `file` (`string`, formato `binary`). As respostas 201, 200, 400, 401, 403, 409, 413, 415, 422 e 429 saem de `.Produces` e `.ProducesProblem` no mapeamento do endpoint, com o `Location` do 201 e o `Retry-After` do 429 declarados como cabeçalhos pelo mesmo transformador.

**Por quê**: o corpo é lido de `HttpRequest`, então a inferência do ASP.NET não enxerga o arquivo. O transformador é o ponto de extensão que o projeto já usa (`ETagHeaderTransformer`).

**Descartado**: trocar o parâmetro do endpoint por `IFormFile` (o ASP.NET leria o formulário antes do código de limites e de erros da 002 e mudaria os códigos de erro).

## R14. Parâmetros de consulta desconhecidos

**Decisão**: um `IEndpointFilter`, `QueryParameterFilter`, aplicado só à lista e ao resumo, com os nomes do contrato. Compara sem diferença de caixa (o binding do ASP.NET já é assim). Um nome fora da lista responde 400 `consulta.parametro_desconhecido`, "A consulta traz um parâmetro que o contrato não tem.", e a mensagem não repete nem o nome nem o valor. O filtro roda depois da autorização, então 401 e 403 vêm antes. A regra vira o ADR 22.

**Por quê**: FR-016. Repetir o nome do parâmetro na resposta poderia devolver, por exemplo, um CPF colado na URL no lugar do nome.

**Descartado**: ignorar e registrar em log (o cliente continua sem saber que o filtro dele não valeu); validar por `[AsParameters]` com `[FromQuery]` fechado (não rejeita nome extra).

## R15. Chave de busca depois do reinício

**Decisão**: um teste de integração sobe a API duas vezes sobre o mesmo banco e as mesmas chaves, o que o `ApiFactory` já permite: envia, descarta a primeira instância, sobe a segunda e reenvia (200 com o mesmo `id`), e consulta por `issuer` e `recipient`, para uma NF-e com emitente CNPJ e uma com emitente CPF. Um controle negativo reinicia com outra `IndexKey` e mostra que o reenvio vira 201 (documento duplicado): é o motivo do aviso do README.

**Por quê**: FR-018 e FR-019 com prova, e o controle negativo evita que o teste passe por um motivo errado.

## R16. Compose em 127.0.0.1

**Decisão**: `"127.0.0.1:${POSTGRES_PORT:-5432}:5432"` e o mesmo para as três portas do RabbitMQ. A verificação declarada confere o texto do arquivo (`docker compose config` resolve as portas e é o comando da verificação).

**Por quê**: FR-020. As duas imagens usam a senha padrão e, publicadas em todas as interfaces, ficariam acessíveis na rede local.

**Descartado**: trocar as senhas padrão (o README e os testes sem Docker dependem delas; o problema é a exposição, e a máquina de desenvolvimento é o escopo).

## R17. Auditoria de dependências e licenças

**Decisão**: a auditoria roda `dotnet list package --vulnerable --include-transitive` em todos os projetos, o teste de licenças já existente (`DependencyPolicyTests`) e a conferência de que `docs/dependencias.md` bate com os pacotes restaurados. A saída vai para `evidencias/auditoria.txt`. Imagens e ferramentas fora dos pacotes entram em `docs/dependencias.md` numa lista com marcadores, e não numa tabela, porque o `DependencyPolicyTests` lê toda linha de tabela desse arquivo como se fosse um pacote.

- `postgres:17.12-alpine`: licença PostgreSQL.
- `rabbitmq:4.4.1-management-alpine`: MPL-2.0 (RabbitMQ) e Apache-2.0.
- `grafana/k6:1.4.2`: AGPL-3.0. Roda como processo separado, sem ser ligado ao código nem distribuído com ele.

**Por quê**: FR-024 e FR-025. A AGPL do k6 não contamina o projeto porque a ferramenta só faz pedidos HTTP, mas a lista aprovada do ADR 21 vale para pacotes, e a exceção precisa estar escrita.

**Descartado**: pôr as imagens na mesma tabela e ensinar o teste a ignorá-las (mudaria o teste existente sem necessidade).
