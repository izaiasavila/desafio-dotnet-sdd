# desafio-dotnet-sdd

API em .NET que recebe XMLs de NF-e, CT-e e NFS-e do padrão nacional e permite consultar e gerenciar os documentos armazenados. Um processo Worker publica no RabbitMQ um evento por documento e monta um resumo diário. Este repositório público é a implementação do desafio como estudo de caso de Spec-Driven Development (SDD). **Docker é opcional**: tudo roda com PostgreSQL e RabbitMQ instalados na máquina, e o Docker Compose do projeto é só um atalho. [Repositório no GitHub](https://github.com/izaiasavila/desafio-dotnet-sdd) · [Enunciado](docs/desafio.md)

O projeto é construído com Spec-Driven Development, usando o [GitHub Spec Kit](https://github.com/github/spec-kit) e o Claude Code. As especificações vêm antes do código, e o agente de IA escreve o código, os testes e a documentação. Uma pessoa define os requisitos e faz o merge de cada pull request; a partir da 002, ela delegou ao agente a aprovação da especificação e a liberação da implementação, e o estudo de caso registra o que isso custou.

## Como rodar a aplicação e os testes

O projeto tem dois processos. A **API** precisa do SDK .NET indicado em [global.json](global.json) e do PostgreSQL 17. O **Worker** precisa também do RabbitMQ 4. Só o Worker usa o RabbitMQ: a API grava os eventos no PostgreSQL, nunca fala com o broker e funciona com ele e com o Worker desligados. O Docker é opcional: cada passo abaixo tem o caminho com e sem ele.

### Pré-requisitos

| Para | Precisa de |
|---|---|
| a API e os testes de unidade | o SDK .NET indicado em [global.json](global.json) e o PostgreSQL 17 |
| o Worker e os testes de integração | o RabbitMQ 4, além do que a API usa |
| as chaves e os exemplos | `openssl` e `curl` |
| o teste de carga (passo 7) | `python3`, `openssl`, o `k6` ou o Docker (que baixa a imagem do k6) |
| o atalho com Docker | Docker e Docker Compose |

```bash
git clone https://github.com/izaiasavila/desafio-dotnet-sdd.git
cd desafio-dotnet-sdd
```

### 1. Subir o PostgreSQL e o RabbitMQ

**Com Docker**, suba os dois com a configuração de desenvolvimento:

```bash
docker compose up -d --wait
```

O Compose publica o PostgreSQL e o RabbitMQ só em `127.0.0.1`, porque os dois usam a senha padrão da imagem: a máquina de desenvolvimento é o único lugar onde eles devem escutar. Se uma porta já estiver em uso, altere `POSTGRES_PORT`, `RABBITMQ_PORT` ou `RABBITMQ_MANAGEMENT_PORT` antes do comando e informe a nova porta às conexões do passo seguinte (`ConnectionStrings__FiscalDocuments` na API e no Worker, `ConnectionStrings__RabbitMq` no Worker).

**Sem Docker**, instale e inicie o PostgreSQL 17 e, para o Worker, o RabbitMQ 4. A configuração de desenvolvimento usa `localhost:5432` com o usuário `postgres` e a senha `postgres`, e `localhost:5672` com o usuário `guest`. Se a sua instalação usar outra configuração, informe as conexões por variável de ambiente nos terminais da API e do Worker:

```bash
export ConnectionStrings__FiscalDocuments="Host=localhost;Database=fiscal_documents;Username=<usuario>;Password=<senha>"
export ConnectionStrings__RabbitMq="amqp://<usuario>:<senha>@localhost:5672/"   # só o Worker usa
```

Crie o banco antes de subir a API: a API não o cria e cai na subida se ele não existir (o Docker Compose já cria o `fiscal_documents`).

```bash
createdb -h localhost -U <usuario> fiscal_documents
```

### 2. Configurar o token e as chaves

A API valida tokens JWT. Em desenvolvimento, quem emite o token é o `dotnet user-jwts`, que guarda a chave de assinatura no `user-secrets` da sua máquina, fora do repositório. O emissor e a audiência de desenvolvimento já estão em `src/FiscalDocuments.Api/appsettings.Development.json`. Crie um token com os quatro escopos:

```bash
TOKEN=$(dotnet user-jwts create --project src/FiscalDocuments.Api \
  --scope documents:read --scope documents:write --scope documents:delete --scope documents:xml \
  --output token)
```

A API usa duas chaves de 32 bytes codificadas em Base64, uma para cifrar o XML e outra para calcular os valores de busca. `ActiveKeyId` identifica a chave de cifra ativa. Execute os comandos uma vez para um banco novo. Os valores ficam no `user-secrets` local.

```bash
dotnet user-secrets set "Encryption:Keys:k1" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
dotnet user-secrets set "Encryption:ActiveKeyId" "k1" --project src/FiscalDocuments.Api
dotnet user-secrets set "Encryption:IndexKey" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
```

Guarde as chaves junto com o backup do banco, em um local seguro. A chave de cifra é necessária para baixar os XMLs já gravados. A chave de busca (`IndexKey`) pertence ao banco: trocá-la num banco existente quebra a detecção de reenvios e a busca por CPF e CNPJ, e todas as instâncias da API usam a mesma. Em produção, configure `Encryption__Keys__k1`, `Encryption__ActiveKeyId` e `Encryption__IndexKey`. A API valida essa configuração ao subir e diz qual chave falta, sem mostrar o valor.

### 3. Rodar a API

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

Ela escuta em `http://localhost:5080` e aplica as quatro migrations na subida: os documentos, o XML cifrado e os eventos a publicar (`documents`, `document_contents`, `outbox_messages`), e o resumo diário (`daily_summaries`, `summarized_documents`). Na primeira subida, o log mostra um `fail` sobre `__EFMigrationsHistory`: é a consulta à tabela de histórico antes de ela existir, e é esperado. Em outro terminal, confira:

```bash
curl -i http://localhost:5080/health/live    # 200 enquanto o processo roda
curl -i http://localhost:5080/health/ready   # 200 com o banco no ar; 503 sem ele
```

Em desenvolvimento, a descrição da API fica em `http://localhost:5080/openapi/v1.json` e a tela de navegação em `http://localhost:5080/scalar`. O `POST /api/documents` aparece na descrição com o corpo `multipart/form-data` e o campo `file`, as respostas do envio e os cabeçalhos `Location` e `Retry-After`.

### 4. Enviar e consultar documentos

Os exemplos fictícios estão em `docs/exemplos/`, um por tipo. Envie os três com o `TOKEN` do passo 2:

```bash
curl -i -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/nfe.xml" http://localhost:5080/api/documents
curl -s -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/cte.xml" http://localhost:5080/api/documents
curl -s -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/nfse.xml" http://localhost:5080/api/documents
```

```json
{"id":"01a22caa-0e1e-71c6-b3dc-959a0f11d798","type":"Nfe","accessKey":"26260511222333000181550010000001231123456780","created":true}
```

A resposta é 201 com o `id`. Reenviar o mesmo arquivo responde 200 com o mesmo `id`, e outro conteúdo com a mesma chave de acesso responde 409. O limite é de 100 envios por minuto por cliente (`RateLimiting:UploadsPerMinute`). Atribua à variável `ID` o `id` da NF-e para os comandos seguintes.

Listar, com filtros e paginação (ordem fixa: emissão do mais recente para o mais antigo):

```bash
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/documents?type=Nfe&issuerUf=PE&issueDateFrom=2026-05-10&issueDateTo=2026-05-10&pageSize=20"
```

```json
{
  "items": [
    {
      "id": "01a22caa-0e1e-71c6-b3dc-959a0f11d798",
      "type": "Nfe",
      "accessKey": "26260511222333000181550010000001231123456780",
      "number": "123",
      "series": "1",
      "issuedAt": "2026-05-10T17:30:00+00:00",
      "issueDate": "2026-05-10",
      "issuerDocument": "11222333000181",
      "issuerUf": "PE",
      "recipientDocument": "***.654.321-**",
      "totalAmount": 1500.00,
      "status": "Received",
      "receivedAt": "2026-11-30T13:34:31.966484+00:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 1,
  "totalPages": 1
}
```

Os filtros são `page`, `pageSize`, `type`, `issuerUf`, `issueDateFrom`, `issueDateTo`, `issuer`, `recipient` e `accessKey`. Os filtros `issuer`, `recipient` (CPF ou CNPJ, com ou sem pontuação, completos) e `accessKey` (chave inteira, sem prefixo) comparam o valor de busca. O CPF e a chave que o contém saem sempre mascarados. Um CPF na URL pode ficar em log de proxy ou no histórico do navegador: a API não o registra, mas o risco existe fora dela.

Ver o detalhe, com a versão no cabeçalho `ETag`:

```bash
curl -i -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/$ID
# HTTP/1.1 200 OK
# ETag: "745"
```

Baixar o XML original, idêntico ao enviado (`documents:xml`, sem cache):

```bash
curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/$ID/xml -o "$ID.xml"
cmp "$ID.xml" docs/exemplos/nfe.xml && echo idêntico
```

Alterar o status, com o `ETag` lido no detalhe (`If-Match` é obrigatório; só vale `Received` para `Reviewed`):

```bash
curl -i -X PATCH -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -H 'If-Match: "745"' -d '{"status":"Reviewed"}' http://localhost:5080/api/documents/$ID
# 200 com o documento e um ETag novo; 412 se a versão mudou; 428 sem If-Match; 422 se a transição não vale
```

Excluir sem apagar o registro (`If-Match` opcional; repetir também responde 204):

```bash
curl -i -X DELETE -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/$ID
# 204. Depois: detalhe, XML e alteração respondem 410, a lista não traz o documento e reenviar o mesmo XML responde 409.
```

### 5. Rodar o Worker e consultar o resumo diário

O Worker publica os eventos que a API gravou, consome cada um e soma o documento no resumo do dia. Ele não precisa das chaves de cifra. Com o PostgreSQL e o RabbitMQ no ar, rode em outro terminal:

```bash
dotnet run --project src/FiscalDocuments.Worker
```

```bash
curl -s -w " %{http_code}\n" http://localhost:5090/health/live    # Healthy 200 enquanto o processo roda
curl -s -w " %{http_code}\n" http://localhost:5090/health/ready   # 200 com banco e broker; 503 sem um deles
```

Os eventos dos documentos enviados no passo 4 esperavam no banco e saem assim que o Worker sobe. Ele sobe mesmo sem o RabbitMQ e fica tentando até conectar; se a conexão cai, volta sozinho. As chaves de configuração do Worker estão em [specs/004-processamento-assincrono/contracts/configuracao.md](specs/004-processamento-assincrono/contracts/configuracao.md).

Consulte um dia, com o escopo `documents:read` e o filtro opcional `issuerUf`:

```bash
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/summaries?date=2026-05-10"
```

```json
{
  "date": "2026-05-10",
  "totalCount": 2,
  "totalAmount": 1820.50,
  "items": [
    { "type": "Cte", "issuerUf": "PE", "documentCount": 1, "totalAmount": 320.50 },
    { "type": "Nfe", "issuerUf": "PE", "documentCount": 1, "totalAmount": 1500.00 }
  ]
}
```

O dia é a data local da emissão. A NFS-e de exemplo foi emitida em 2026-05-11 (`dhProc`; o `dhEmi` da DPS não conta) e aparece em `date=2026-05-11`. Cada documento soma uma vez só, mesmo que o evento chegue mais de uma vez, e um documento excluído continua contado, porque foi recebido naquele dia.

Uma falha ao somar espera 10 segundos, 1 minuto e 5 minutos antes de ir para a fila `documents.summary.error`. Uma mensagem fora do contrato vai, sem o corpo, para `documents.summary.rejected`. Depois de corrigir a causa das falhas, devolva ao fluxo os eventos que esgotaram as tentativas:

```bash
dotnet run --project src/FiscalDocuments.Worker -- reprocess-errors
# Mensagens devolvidas da fila de erro: 0
```

Só a fila `documents.summary.error` é reprocessada. As rejeitadas por contrato ficam onde estão, e um evento que já tinha sido somado não muda o resumo.

### 6. Rodar os testes

**Com Docker**, a suíte sobe o próprio PostgreSQL e o próprio RabbitMQ em contêineres, sem usar os do passo 1:

```bash
dotnet test
```

**Sem Docker**, use instâncias de desenvolvimento do PostgreSQL e do RabbitMQ, com uma conta PostgreSQL que possa criar e remover os bancos temporários da suíte e uma conta RabbitMQ com acesso a um vhost de testes. Substitua os campos entre `<>` pelas credenciais locais:

```bash
rabbitmqctl add_vhost fiscal-tests
rabbitmqctl set_permissions -p fiscal-tests "<usuario>" ".*" ".*" ".*"

export FISCAL_TESTS_POSTGRES="Host=localhost;Username=<usuario>;Password=<senha>"
export FISCAL_TESTS_RABBITMQ="amqp://<usuario>:<senha>@localhost:5672/fiscal-tests"
dotnet test
```

Com essas duas variáveis definidas, os testes não usam o Docker. Os dois testes de queda do broker precisam de um broker próprio e ficam ignorados nesse modo.

A suíte tem testes de unidade, de integração com banco e broker reais e de arquitetura. Para conferir que cada requisito das specs tem um teste ou uma verificação:

```bash
dotnet run tools/rastreabilidade.cs -- --executar-verificacoes
```

### 7. Rodar o teste de carga

O teste de carga mede o envio e as consultas com o k6, nos limites de [docs/arquitetura.md](docs/arquitetura.md#limites-de-desempenho): 20 usuários virtuais por 30 segundos em cada cenário, cerca de 100 mil documentos no banco, 2 APIs e 2 Workers compilados em Release. Ele precisa do Docker, do `dotnet`, do `python3` e do `openssl`, e do `k6` instalado ou da imagem `grafana/k6:1.4.2`, que o próprio comando baixa. Com o PostgreSQL e o RabbitMQ do passo 1 no ar:

```bash
tests/load/rodar.sh
```

O comando usa um banco (`fiscal_documents_carga`) e um vhost (`carga`) só dele, recriados a cada execução e apagados no fim; o banco e as filas de desenvolvimento não são tocados. As chaves e os tokens são gerados a cada execução e não ficam em arquivo. A massa leva menos de 1 minuto e a execução inteira cerca de 4 minutos na máquina de referência. O resultado, com o p95 e a taxa de erro de cada cenário, a descrição da máquina e a prova de que todo documento enviado entrou no resumo, fica em `specs/005-qualidade-e-performance/evidencias/carga.txt`. O código de saída é 0 se tudo passou, 1 se um limite foi ultrapassado e 3 se a integridade não bateu. `--quantidade N` muda o tamanho da massa, para um teste rápido.

## Decisões de arquitetura e modelagem

- **PostgreSQL com EF Core.** As consultas filtram campos estruturados por data, UF e CPF/CNPJ. O PostgreSQL permite usar índices para esses filtros e um índice único para impedir duplicatas mesmo com uploads simultâneos. A gravação do documento, do XML cifrado e do evento usa uma única transação. No desenho avaliado com MongoDB, essa transação envolveria coleções distintas e exigiria um replica set também no ambiente local. [ADR da escolha do banco](docs/adr/0004-usar-postgresql.md)
- **Camadas e persistência.** O domínio concentra as regras fiscais, a aplicação coordena os casos de uso, a infraestrutura implementa persistência, mensageria e proteção de dados, e a API expõe o contrato HTTP. O banco separa os dados consultáveis (`documents`), o XML cifrado (`document_contents`), os eventos a publicar (`outbox_messages`) e o resumo (`daily_summaries`). A versão em `ETag` protege alterações concorrentes e a exclusão é lógica, preservando o histórico. [Arquitetura](docs/arquitetura.md) · [Modelo de dados da ingestão](specs/002-ingestao/data-model.md) · [ADR de alteração e exclusão](docs/adr/0014-manter-o-documento-imutavel-e-excluir-sem-apagar.md)
- **Dois processos.** A API atende os pedidos HTTP e nunca fala com o RabbitMQ. O Worker publica os eventos e monta o resumo, e pode rodar em mais de uma instância. Cada um expõe `/health/live` e `/health/ready`, e os dois recusam subir com configuração inválida. [ADR do Worker e da saúde](docs/adr/0020-expor-health-checks.md) · [ADR da configuração](docs/adr/0018-validar-a-configuracao-na-subida.md)
- **Reenvio e mensageria.** A chave fiscal identifica o documento e o SHA-256 compara os bytes do XML. Um reenvio idêntico reutiliza o identificador e conteúdo diferente com a mesma chave gera conflito. O outbox é gravado na mesma transação do upload, e o Worker publica com confirmação do broker, pegando os eventos com `FOR UPDATE SKIP LOCKED` para dois Workers não publicarem o mesmo. O consumidor soma cada documento uma vez só, por uma tabela de documentos já somados, e trata falhas com esperas em filas do RabbitMQ, fila de erro e reprocessamento. [ADR de reenvio](docs/adr/0006-tratar-reenvio-de-documentos.md) · [ADR do outbox](docs/adr/0009-publicar-eventos-com-outbox.md) · [ADR do resumo](docs/adr/0011-montar-o-resumo-diario-no-worker.md) · [ADR das falhas no consumo](docs/adr/0012-tratar-falhas-no-consumo.md)
- **Erros e limites.** Todos os erros seguem o formato ProblemDetails com um `code` estável para quem integra. O envio tem limite por cliente, e o arquivo tem até 1 MiB. [ADR dos erros](docs/adr/0016-responder-erros-com-problemdetails.md) · [ADR do limite de envios](docs/adr/0017-limitar-os-envios-por-cliente.md)

## Como tratamos dados sensíveis

- O XML é cifrado com **AES-256-GCM** em uma tabela separada. Cada registro identifica a chave de cifra usada. O download exige o escopo `documents:xml`, devolve os bytes originais e instrui o cliente a não armazenar a resposta em cache. [ADR de cifra](docs/adr/0007-cifrar-o-xml-guardado.md)
- O CPF e a chave fiscal que contém CPF ficam mascarados fora do XML. A busca exata usa **HMAC-SHA256** com uma chave própria. O CNPJ permanece visível. Os endpoints validam JWT e exigem o escopo da operação. [ADR de proteção do CPF](docs/adr/0008-proteger-o-cpf-com-hmac.md) · [ADR de autenticação](docs/adr/0013-autenticar-com-jwt-e-escopos.md)
- O evento leva apenas ID do documento, tipo, data local de emissão, UF do emitente e valor, e o resumo guarda só contagens e somas. Uma mensagem fora do contrato vai para a fila de rejeitadas sem o corpo, com o motivo como um código fechado, e o Worker só copia os cabeçalhos conhecidos, para um dado pessoal que chegue numa mensagem não se espalhar. [ADR do evento](docs/adr/0010-manter-o-evento-minimo-e-sem-dado-pessoal.md) · [ADR das falhas no consumo](docs/adr/0012-tratar-falhas-no-consumo.md)
- Os logs registram identificadores e operações. As mensagens de erro citam o campo, nunca o valor. O leitor XML bloqueia DTD e resolução externa, e os arquivos de exemplo são fictícios. Em ambientes com proxy, omita a query string dos logs de acesso para proteger os valores dos filtros. [Regras de segurança](docs/arquitetura.md#segurança)
- Nenhum segredo fica no repositório. As únicas senhas versionadas são as padrão dos contêineres locais descartáveis (`docker-compose.yml` e `appsettings.Development.json`); fora da máquina de desenvolvimento, as conexões e as chaves vêm de variáveis de ambiente.

## Possíveis melhorias com mais tempo

O que ficou fora do escopo de propósito, com o motivo no ADR de cada item (a lista é a de "Fora do escopo" do [ROADMAP](ROADMAP.md)):

- **validação além da listada (XSD, assinatura, SEFAZ, dígitos verificadores, versão do leiaute, coerência entre chave e campos)**: o sistema valida o leiaute e os campos que usa, e não a nota inteira. [ADR 19](docs/adr/0019-aceitar-os-leiautes-e-limitar-a-validacao.md)
- **eventos fiscais (cancelamento, carta de correção)**: um XML de evento responde 422. [ADR 19](docs/adr/0019-aceitar-os-leiautes-e-limitar-a-validacao.md)
- **vários tenants na mesma instalação**: os escopos valem para a instalação inteira. [ADR 13](docs/adr/0013-autenticar-com-jwt-e-escopos.md)
- **recifrar conteúdos antigos**: trocar a chave de cifra ativa não pede migração, mas aposentar uma chave antiga pediria recifrar. [ADR 7](docs/adr/0007-cifrar-o-xml-guardado.md)
- **trocar a chave do HMAC**: quebraria a detecção de reenvios e a busca por CPF e CNPJ, e pede reindexar o banco. [ADR 8](docs/adr/0008-proteger-o-cpf-com-hmac.md)
- **armazenamento de objetos para os XMLs**: o XML de até 1 MiB fica cifrado no PostgreSQL, na mesma transação do documento. [ADR 4](docs/adr/0004-usar-postgresql.md)
- **contador de limite compartilhado entre instâncias**: hoje cada instância da API conta os próprios envios. [ADR 17](docs/adr/0017-limitar-os-envios-por-cliente.md)
- **alarme de fila de erro**: quem opera olha as filas de erro e de rejeitadas e reprocessa à mão. [ADR 12](docs/adr/0012-tratar-falhas-no-consumo.md)
- **OpenTelemetry e as demais ferramentas da constitution, princípio V**: a observabilidade é de logs, e a simplicidade pesou mais que o conjunto de ferramentas.

Ficaram também, sem ADR por serem de continuidade: a API criar o banco quando ele não existe (hoje ela cai na subida, e o README manda criá-lo), detectar na subida uma chave de busca trocada num banco existente, expor métricas do Worker (eventos pendentes, tempo até o resumo) e trocar os tokens de desenvolvimento por um provedor de identidade real, mantendo os quatro escopos.

## Situação

O projeto está completo: as etapas 001 a 006 estão na `main`. A API recebe, lista, filtra, detalha, baixa, revisa e exclui documentos e consulta o resumo diário. O Worker publica os eventos, monta o resumo e trata falhas e reprocessamentos. O desempenho foi medido com o k6, o resumo foi provado correto com duas APIs e dois Workers, cada requisito das specs tem um teste ou uma verificação, e as dependências foram auditadas. O script de métricas mede, por feature, os tokens, o tempo do agente e a espera humana a partir das transcrições do Claude Code, que ficam só na máquina de quem desenvolveu, e o estudo de caso lê esses números.

Evidências: [ingestão](specs/002-ingestao/evidencias/validacao.txt) · [gerenciamento](specs/003-gerenciamento/evidencias/validacao.txt) · [processamento assíncrono](specs/004-processamento-assincrono/evidencias/validacao.txt) · [carga e integridade](specs/005-qualidade-e-performance/evidencias/carga.txt) · [matriz requisito → teste](docs/matriz-requisitos.md) · [entrega](specs/006-entrega/evidencias/validacao.txt).

Estudo de caso: [medição](docs/estudo-de-caso/metricas-medicao.md) · [métricas por feature](docs/estudo-de-caso/metricas.md) · [leitura](docs/estudo-de-caso/leitura.md) · [intervenções](docs/estudo-de-caso/intervencoes.md) · [prompts](docs/estudo-de-caso/prompts.md).

Limites conhecidos, além dos de "Possíveis melhorias com mais tempo": a API não cria o banco e cai na subida se ele não existe (o README manda criá-lo), e o fluxo de SDD teve exceções, que a [leitura do estudo de caso](docs/estudo-de-caso/leitura.md#onde-o-fluxo-de-sdd-não-foi-seguido-à-risca) lista.

| Etapa | Situação |
|---|---|
| Plano aprovado ([docs/estudo-de-caso/plano-aprovado.md](docs/estudo-de-caso/plano-aprovado.md)) | feito |
| Constitution, [arquitetura](docs/arquitetura.md), [roadmap](ROADMAP.md) e [ADRs](docs/adr) | feito |
| 001 Fundação | feito |
| 002 Ingestão de documentos | feito |
| 003 Gerenciamento de documentos | feito |
| 004 Processamento assíncrono | feito |
| 005 Qualidade e performance | feito |
| 006 Entrega | feito |
