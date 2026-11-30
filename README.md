# desafio-dotnet-sdd

API em .NET que recebe XMLs de documentos fiscais (NF-e, CT-e e NFS-e), guarda os dados, publica um evento por documento e monta um resumo diário. O enunciado está em [docs/desafio.md](docs/desafio.md).

O projeto é construído com Spec-Driven Development, usando o [GitHub Spec Kit](https://github.com/github/spec-kit) e o Claude Code. As especificações vêm antes do código, e o agente de IA escreve o código, os testes e a documentação. Uma pessoa define os requisitos, aprova as especificações e revisa cada pull request.

## Como rodar

A API precisa de um PostgreSQL 17 e, a partir da 002, de um RabbitMQ 4. Escolha uma das duas rotas abaixo para tê-los. O resto é igual nas duas.

Pré-requisitos: o SDK .NET da versão de [global.json](global.json) e, na rota com Docker, o Docker.

### Token de desenvolvimento

A API valida tokens JWT. Em desenvolvimento, quem emite o token é o `dotnet user-jwts`, que guarda a chave de assinatura no `user-secrets` da sua máquina, fora do repositório. Crie um token uma vez:

```bash
dotnet user-jwts create --project src/FiscalDocuments.Api --scope documents:read --scope documents:write
```

O emissor e a audiência de desenvolvimento já estão em `src/FiscalDocuments.Api/appsettings.Development.json`. A API não sobe sem eles e diz qual chave falta.

### Chaves de cifra e de busca

A API cifra o XML recebido e guarda só valores de busca dos CPFs, então precisa de três chaves, cada uma com 32 bytes em Base64. Elas ficam no `user-secrets`, nunca no repositório:

```bash
dotnet user-secrets set "Encryption:Keys:k1" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
dotnet user-secrets set "Encryption:ActiveKeyId" "k1" --project src/FiscalDocuments.Api
dotnet user-secrets set "Encryption:IndexKey" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
```

Sem elas a API não sobe, e a mensagem diz qual falta. **Guarde um backup das chaves**: perdê-las torna ilegíveis os XMLs já gravados com elas. Em produção, as mesmas chaves vêm das variáveis `Encryption__Keys__k1`, `Encryption__ActiveKeyId` e `Encryption__IndexKey`.

### Enviar um documento

Os exemplos fictícios estão em `docs/exemplos/`. Com um token que tenha o escopo `documents:write` (veja acima, e crie com `--scope documents:write`):

```bash
curl -i -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/nfe.xml" http://localhost:5080/api/documents
```

A resposta é 201 com o `id` e a chave de acesso. Reenviar o mesmo arquivo responde 200 com o mesmo `id`. O limite é de 100 envios por minuto por cliente (`RateLimiting:UploadsPerMinute`).

### Consultar e manter os documentos

Crie um token com os quatro escopos (`--scope documents:read --scope documents:write --scope documents:delete --scope documents:xml`). Os exemplos supõem `TOKEN` com ele e um documento enviado, com o `id` em `ID`.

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

Se uma porta já estiver em uso, troque-a no compose com `POSTGRES_PORT`, `RABBITMQ_PORT` ou `RABBITMQ_MANAGEMENT_PORT` e aponte a API para a nova com a variável `ConnectionStrings__FiscalDocuments`.

## Sem Docker

Instale o PostgreSQL 17 e o RabbitMQ 4 e deixe-os nas portas padrão. A configuração de desenvolvimento usa o usuário `postgres` com a senha `postgres` em `localhost:5432`. Se o seu PostgreSQL for diferente, informe a conexão por variável de ambiente:

```bash
export ConnectionStrings__FiscalDocuments="Host=localhost;Database=fiscal_documents;Username=<usuario>;Password=<senha>"
```

O usuário precisa poder criar bancos: a API cria o banco `fiscal_documents` na primeira subida. Rode a API como na rota com Docker:

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

Para os testes, aponte para servidores só dos testes. A suíte cria e apaga bancos neles, e usa um vhost próprio no RabbitMQ:

```bash
rabbitmqctl add_vhost fiscal-tests
rabbitmqctl set_permissions -p fiscal-tests <usuario> ".*" ".*" ".*"

export FISCAL_TESTS_POSTGRES="Host=localhost;Username=<usuario>;Password=<senha>"
export FISCAL_TESTS_RABBITMQ="amqp://<usuario>:<senha>@localhost:5672/fiscal-tests"
dotnet test
```

Com essas duas variáveis definidas, os testes não usam o Docker.

## Situação

Em construção. A fundação (001) está no ar e a ingestão (002) está no ar. A gerência (003) está em revisão: a API recebe NF-e, CT-e e NFS-e, guarda o XML cifrado e o CPF protegido, lista e filtra, mostra o detalhe, baixa o XML, altera o status e exclui sem apagar. Ainda não publica o evento.

| Etapa | Situação |
|---|---|
| Plano aprovado ([docs/estudo-de-caso/plano-aprovado.md](docs/estudo-de-caso/plano-aprovado.md)) | feito |
| Constitution, [arquitetura](docs/arquitetura.md), [roadmap](ROADMAP.md) e [ADRs](docs/adr) | feito |
| 001 Fundação | feito |
| 002 Ingestão de documentos | feito |
| 003 Gerenciamento de documentos | em revisão |
| 004 Processamento assíncrono | a fazer |
| 005 Qualidade e performance | a fazer |
| 006 Entrega | a fazer |
