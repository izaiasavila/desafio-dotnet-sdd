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

Em construção. A fundação (001) está no ar e a ingestão (002) está em revisão: a API recebe NF-e, CT-e e NFS-e, guarda o XML cifrado e o CPF protegido e deixa o evento pronto para sair. Ainda não lista nem publica.

| Etapa | Situação |
|---|---|
| Plano aprovado ([docs/estudo-de-caso/plano-aprovado.md](docs/estudo-de-caso/plano-aprovado.md)) | feito |
| Constitution, [arquitetura](docs/arquitetura.md), [roadmap](ROADMAP.md) e [ADRs](docs/adr) | feito |
| 001 Fundação | feito |
| 002 Ingestão de documentos | em revisão |
| 003 Gerenciamento de documentos | a fazer |
| 004 Processamento assíncrono | a fazer |
| 005 Qualidade e performance | a fazer |
| 006 Entrega | a fazer |
