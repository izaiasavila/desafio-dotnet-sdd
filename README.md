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

## Com Docker

Suba o PostgreSQL e o RabbitMQ:

```bash
docker compose up -d --wait
```

Rode a API:

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

Ela aplica as migrations na subida e escuta em `http://localhost:5080`. Na primeira subida, o log mostra um `fail` sobre `__EFMigrationsHistory`: é a consulta à tabela de histórico antes de ela existir, e é esperado.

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

Em construção. A fundação (001) está em revisão: a API sobe, autentica por escopo, informa a saúde e documenta-se em desenvolvimento, mas ainda não recebe documentos.

| Etapa | Situação |
|---|---|
| Plano aprovado ([docs/estudo-de-caso/plano-aprovado.md](docs/estudo-de-caso/plano-aprovado.md)) | feito |
| Constitution, [arquitetura](docs/arquitetura.md), [roadmap](ROADMAP.md) e [ADRs](docs/adr) | feito |
| 001 Fundação | em revisão |
| 002 Ingestão de documentos | a fazer |
| 003 Gerenciamento de documentos | a fazer |
| 004 Processamento assíncrono | a fazer |
| 005 Qualidade e performance | a fazer |
| 006 Entrega | a fazer |
