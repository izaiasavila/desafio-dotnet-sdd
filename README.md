# desafio-dotnet-sdd

API em .NET que recebe XMLs de NF-e, CT-e e NFS-e do padrão nacional e permite consultar e gerenciar os documentos armazenados. Este repositório público é a implementação do desafio como estudo de caso de Spec-Driven Development (SDD). Um processo Worker publica no RabbitMQ um evento por documento e monta um resumo diário. [Repositório no GitHub](https://github.com/izaiasavila/desafio-dotnet-sdd) · [Enunciado](docs/desafio.md)

O projeto é construído com Spec-Driven Development, usando o [GitHub Spec Kit](https://github.com/github/spec-kit) e o Claude Code. As especificações vêm antes do código, e o agente de IA escreve o código, os testes e a documentação. Uma pessoa define os requisitos, aprova as especificações e revisa cada pull request.

## Como rodar a aplicação e os testes

A API precisa do SDK .NET indicado em [global.json](global.json) e de PostgreSQL 17. Só o Worker usa o RabbitMQ 4: a API grava os eventos no PostgreSQL e funciona com o broker e o Worker desligados. A suíte de integração usa os dois.

```bash
git clone https://github.com/izaiasavila/desafio-dotnet-sdd.git
cd desafio-dotnet-sdd
```

Configure as chaves de desenvolvimento uma vez e siga a seção [Sem Docker](#sem-docker) ou [Com Docker](#com-docker) para subir a API e rodar a suíte. Os exemplos abaixo usam um token de desenvolvimento.

### Token de desenvolvimento

A API valida tokens JWT. Em desenvolvimento, quem emite o token é o `dotnet user-jwts`, que guarda a chave de assinatura no `user-secrets` da sua máquina, fora do repositório. Crie um token uma vez:

```bash
TOKEN=$(dotnet user-jwts create --project src/FiscalDocuments.Api \
  --scope documents:read --scope documents:write --scope documents:delete --scope documents:xml \
  --output token)
```

O emissor e a audiência de desenvolvimento já estão em `src/FiscalDocuments.Api/appsettings.Development.json`. A API não sobe sem eles e diz qual chave falta.

### Chaves de cifra e de busca

A API usa duas chaves de 32 bytes codificadas em Base64, uma para cifrar o XML e outra para calcular os valores de busca. `ActiveKeyId` identifica a chave de cifra ativa. Execute os comandos uma vez para um banco novo. Os valores ficam no `user-secrets` local.

```bash
dotnet user-secrets set "Encryption:Keys:k1" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
dotnet user-secrets set "Encryption:ActiveKeyId" "k1" --project src/FiscalDocuments.Api
dotnet user-secrets set "Encryption:IndexKey" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
```

A API valida essa configuração ao subir. Guarde as chaves junto com o backup do banco, em um local seguro. A chave de cifra é necessária para baixar os XMLs já gravados. Reutilize a mesma `IndexKey` com o mesmo banco para preservar as buscas e a detecção de reenvios. Em produção, configure `Encryption__Keys__k1`, `Encryption__ActiveKeyId` e `Encryption__IndexKey`.

### Enviar um documento

Os exemplos fictícios estão em `docs/exemplos/`. Use o `TOKEN` gerado acima para enviar uma NF-e.

```bash
curl -i -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/nfe.xml" http://localhost:5080/api/documents
```

A resposta é 201 com o `id` e a chave de acesso. Reenviar o mesmo arquivo responde 200 com o mesmo `id`. O limite é de 100 envios por minuto por cliente (`RateLimiting:UploadsPerMinute`).

### Consultar e manter os documentos

Use o mesmo `TOKEN` e atribua à variável `ID` o identificador devolvido no upload.

Listar, com filtros e paginação (ordem fixa: emissão do mais recente para o mais antigo):

```bash
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/documents?type=Nfe&issuerUf=PE&issueDateFrom=2026-05-10&issueDateTo=2026-05-10&pageSize=20"
```

```json
{
  "items": [
    {
      "id": "0193c5a2-7b1e-7c3a-9d4f-5e6a7b8c9d0e",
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
      "receivedAt": "2026-11-30T10:00:00+00:00"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 1,
  "totalPages": 1
}
```

Os filtros `issuer`, `recipient` (CPF ou CNPJ, com ou sem pontuação, completos) e `accessKey` (chave inteira, sem prefixo) comparam o valor de busca. O CPF e a chave que o contém saem sempre mascarados. Um CPF na URL pode ficar em log de proxy ou no histórico do navegador: a API não o registra, mas o risco existe fora dela.

Ver o detalhe, com a versão no cabeçalho `ETag`:

```bash
curl -i -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/$ID
# HTTP/1.1 200 OK
# ETag: "1234"
```

Baixar o XML original, idêntico ao enviado (`documents:xml`, sem cache):

```bash
curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/$ID/xml -o "$ID.xml"
```

Alterar o status, com a versão lida no detalhe (`If-Match` é obrigatório; só vale `Received` para `Reviewed`):

```bash
curl -i -X PATCH -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -H 'If-Match: "1234"' -d '{"status":"Reviewed"}' http://localhost:5080/api/documents/$ID
# 200 com o documento e um ETag novo; 412 se a versão mudou; 428 sem If-Match; 422 se a transição não vale
```

Excluir sem apagar o registro (`If-Match` opcional; repetir também responde 204):

```bash
curl -i -X DELETE -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/$ID
# 204. Depois: detalhe, XML e alteração respondem 410, a lista não traz o documento e reenviar o mesmo XML responde 409.
```

### Rodar o Worker

O Worker publica os eventos que a API grava, consome cada um e soma o documento no resumo do dia. Ele não precisa das chaves de cifra. Com o PostgreSQL e o RabbitMQ no ar (`docker compose up -d --wait`), rode em outro terminal:

```bash
dotnet run --project src/FiscalDocuments.Worker
curl -s -w " %{http_code}\n" http://localhost:5090/health/live    # Healthy 200 enquanto o processo roda
curl -s -w " %{http_code}\n" http://localhost:5090/health/ready   # 200 com banco e broker; 503 sem um deles
```

Ele sobe mesmo sem o RabbitMQ e fica tentando até conectar; se a conexão cai, volta sozinho. Uma falha ao somar espera 10 segundos, 1 minuto e 5 minutos antes de ir para a fila `documents.summary.error`. Uma mensagem fora do contrato vai, sem o corpo, para `documents.summary.rejected`. As chaves do Worker estão em [specs/004-processamento-assincrono/contracts/configuracao.md](specs/004-processamento-assincrono/contracts/configuracao.md).

### Consultar o resumo diário

Com um token de escopo `documents:read`, consulte um dia, com o filtro opcional da UF do emitente:

```bash
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/summaries?date=2026-05-10"
```

```json
{
  "date": "2026-05-10",
  "totalCount": 3,
  "totalAmount": 2620.50,
  "items": [
    { "type": "Cte", "issuerUf": "PE", "documentCount": 1, "totalAmount": 320.50 },
    { "type": "Nfe", "issuerUf": "PE", "documentCount": 2, "totalAmount": 2300.00 }
  ]
}
```

O dia é a data local da emissão. Cada documento soma uma vez só, mesmo que o evento chegue mais de uma vez, e um documento excluído continua contado, porque foi recebido naquele dia.

### Reprocessar a fila de erro

Depois de corrigir a causa das falhas, devolva ao fluxo os eventos que esgotaram as tentativas:

```bash
dotnet run --project src/FiscalDocuments.Worker -- reprocess-errors
# Mensagens devolvidas da fila de erro: 3
```

Só a fila `documents.summary.error` é reprocessada. As rejeitadas por contrato ficam onde estão, e um evento que já tinha sido somado não muda o resumo.

## Com Docker

Suba o PostgreSQL e o RabbitMQ:

```bash
docker compose up -d --wait
```

Rode a API:

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

Ela aplica as migrations na subida (a `Ingestao` cria as tabelas `documents`, `document_contents` e `outbox_messages`) e escuta em `http://localhost:5080`. Na primeira subida, o log mostra um `fail` sobre `__EFMigrationsHistory`: é a consulta à tabela de histórico antes de ela existir, e é esperado.

Confira:

```bash
curl -i http://localhost:5080/health/live
curl -i http://localhost:5080/health/ready
```

Em desenvolvimento, a descrição da API fica em `http://localhost:5080/openapi/v1.json` e a tela de navegação em `http://localhost:5080/scalar`.

Rode os testes. Eles sobem o próprio PostgreSQL e o próprio RabbitMQ em contêineres:

```bash
dotnet test
```

Se a porta do PostgreSQL já estiver em uso, altere `POSTGRES_PORT` no Compose e informe a nova porta na variável `ConnectionStrings__FiscalDocuments` da API. As portas do RabbitMQ podem ser alteradas por `RABBITMQ_PORT` e `RABBITMQ_MANAGEMENT_PORT`.

## Sem Docker

Instale e inicie o PostgreSQL 17 localmente. A configuração de desenvolvimento aponta para `localhost:5432`, com o usuário `postgres` e a senha `postgres`. Se o seu PostgreSQL usar outra configuração, informe a conexão por variável de ambiente.

```bash
export ConnectionStrings__FiscalDocuments="Host=localhost;Database=fiscal_documents;Username=<usuario>;Password=<senha>"
```

O usuário precisa poder criar bancos: a API cria o banco `fiscal_documents` na primeira subida. Rode a API como na rota com Docker:

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

Para rodar a suíte completa sem Docker, instale e inicie também o RabbitMQ 4. Use instâncias de desenvolvimento com uma conta PostgreSQL que possa criar e remover os bancos temporários da suíte e uma conta RabbitMQ com acesso ao vhost de testes. Substitua os campos entre `<>` pelas credenciais locais.

```bash
rabbitmqctl add_vhost fiscal-tests
rabbitmqctl set_permissions -p fiscal-tests "<usuario>" ".*" ".*" ".*"

export FISCAL_TESTS_POSTGRES="Host=localhost;Username=<usuario>;Password=<senha>"
export FISCAL_TESTS_RABBITMQ="amqp://<usuario>:<senha>@localhost:5672/fiscal-tests"
dotnet test
```

Com essas duas variáveis definidas, os testes não usam o Docker.

## Decisões de arquitetura e modelagem

- **PostgreSQL com EF Core.** As consultas filtram campos estruturados por data, UF e CPF/CNPJ. O PostgreSQL permite usar índices para esses filtros e um índice único para impedir duplicatas mesmo com uploads simultâneos. A gravação do documento, do XML cifrado e do evento usa uma única transação. No desenho avaliado com MongoDB, essa transação envolveria coleções distintas e exigiria um replica set também no ambiente local. [ADR da escolha do banco](docs/adr/0004-usar-postgresql.md)
- **Camadas e persistência.** O domínio concentra as regras fiscais, a aplicação coordena os casos de uso, a infraestrutura implementa persistência e proteção de dados, e a API expõe o contrato HTTP. O banco separa os dados consultáveis (`documents`), o XML cifrado (`document_contents`) e os eventos a publicar (`outbox_messages`). A versão em `ETag` protege alterações concorrentes e a exclusão é lógica, preservando o histórico. [Arquitetura](docs/arquitetura.md) · [Modelo de dados da ingestão](specs/002-ingestao/data-model.md) · [ADR de alteração e exclusão](docs/adr/0014-manter-o-documento-imutavel-e-excluir-sem-apagar.md)
- **Reenvio e mensageria.** A chave fiscal identifica o documento e o SHA-256 compara os bytes do XML. Um reenvio idêntico reutiliza o identificador e conteúdo diferente com a mesma chave gera conflito. O outbox é gravado na mesma transação do upload, e o Worker publica com confirmação do broker. O consumidor soma cada documento uma vez só, por uma tabela de documentos já somados, e trata falhas com esperas em filas do RabbitMQ, fila de erro e reprocessamento. [ADR de reenvio](docs/adr/0006-tratar-reenvio-de-documentos.md) · [ADR do outbox](docs/adr/0009-publicar-eventos-com-outbox.md) · [ADR do resumo](docs/adr/0011-montar-o-resumo-diario-no-worker.md) · [ADR das falhas no consumo](docs/adr/0012-tratar-falhas-no-consumo.md)

## Como tratamos dados sensíveis

- O XML é cifrado com **AES-256-GCM** em uma tabela separada. Cada registro identifica a chave de cifra usada. O download exige o escopo `documents:xml`, devolve os bytes originais e instrui o cliente a não armazenar a resposta em cache. [ADR de cifra](docs/adr/0007-cifrar-o-xml-guardado.md)
- O CPF e a chave fiscal que contém CPF ficam mascarados fora do XML. A busca exata usa **HMAC-SHA256** com uma chave própria. O CNPJ permanece visível. Os endpoints validam JWT e exigem o escopo da operação. [ADR de proteção do CPF](docs/adr/0008-proteger-o-cpf-com-hmac.md) · [ADR de autenticação](docs/adr/0013-autenticar-com-jwt-e-escopos.md)
- O evento no outbox leva apenas ID do documento, tipo, data local de emissão, UF do emitente e valor. Os logs registram identificadores e operações. O leitor XML bloqueia DTD e resolução externa, e os arquivos de exemplo são fictícios. Em ambientes com proxy, omita a query string dos logs de acesso para proteger os valores dos filtros. [ADR do evento](docs/adr/0010-manter-o-evento-minimo-e-sem-dado-pessoal.md) · [Regras de segurança](docs/arquitetura.md#segurança)

## Possíveis melhorias com mais tempo

- Completar o contrato do upload no OpenAPI, incluindo o arquivo multipart, o `201` e os erros, para permitir testar todo o envio pelo Scalar.
- Medir ingestão e consultas com k6, com volume de dados representativo, e usar os resultados para ajustar as consultas e os índices.
- Compartilhar o limite de envios entre instâncias da API e adicionar alertas operacionais para a fila de erro após a entrega do Worker.

## Situação

As etapas 001 a 003 estão na `main`, e a 004 está em revisão. A API recebe, lista, filtra, detalha, baixa, revisa e exclui documentos e consulta o resumo diário. O Worker publica os eventos, monta o resumo e trata falhas e reprocessamentos. [Validação da ingestão](specs/002-ingestao/evidencias/validacao.txt) · [Validação do gerenciamento](specs/003-gerenciamento/evidencias/validacao.txt) · [Validação do processamento assíncrono](specs/004-processamento-assincrono/evidencias/validacao.txt)

| Etapa | Situação |
|---|---|
| Plano aprovado ([docs/estudo-de-caso/plano-aprovado.md](docs/estudo-de-caso/plano-aprovado.md)) | feito |
| Constitution, [arquitetura](docs/arquitetura.md), [roadmap](ROADMAP.md) e [ADRs](docs/adr) | feito |
| 001 Fundação | feito |
| 002 Ingestão de documentos | feito |
| 003 Gerenciamento de documentos | feito |
| 004 Processamento assíncrono | em revisão |
| 005 Qualidade e performance | a fazer |
| 006 Entrega | a fazer |
