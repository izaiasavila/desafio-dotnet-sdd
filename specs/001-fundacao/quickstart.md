# Guia de validação: Fundação

Como provar, de ponta a ponta, que a feature funciona. Os comandos são os do README final (seção "Como rodar"). Este guia aponta para os contratos em vez de repetir.

## Pré-requisitos

- SDK .NET da versão de `global.json`.
- Docker, **ou** PostgreSQL 17 e RabbitMQ 4 instalados.

## 1. Subir o ambiente

Com Docker:

```bash
docker compose up -d --wait
```

Sem Docker: PostgreSQL e RabbitMQ instalados nas portas padrão. Para o PostgreSQL com outra senha, guarde a conexão no `user-secrets` (`contracts/configuracao.md`).

## 2. Rodar a API

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
```

Esperado: a API aplica a migration `Fundacao` e escuta em `http://localhost:5080`.

## 3. Conferir saúde e documentação

```bash
curl -i http://localhost:5080/health/live     # 200 Healthy
curl -i http://localhost:5080/health/ready    # 200 Healthy
curl -i http://localhost:5080/openapi/v1.json # 200, documento OpenAPI
```

Abra `http://localhost:5080/scalar`. Pare o PostgreSQL e confira que `/health/ready` passa a 503 em até 5 segundos e `/health/live` continua 200.

## 4. Conferir a configuração

Apague `ConnectionStrings__FiscalDocuments` do ambiente e do `appsettings.Development.json` e suba a API: ela termina em até 10 segundos com `Configuração inválida: ConnectionStrings:FiscalDocuments: ausente`.

## 5. Conferir o acesso

Em `/api` ainda não há endpoint de negócio. Os testes de integração provam o acesso com os endpoints de prova (`contracts/http.md`):

```bash
dotnet test --filter "FullyQualifiedName~Auth|FullyQualifiedName~Errors"
```

## 6. Rodar tudo

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
dotnet run tools/rastreabilidade.cs
```

Esperado: build sem avisos, todos os testes passando, formatação limpa e a rastreabilidade sem FR sem evidência. A política de versões e de licenças roda dentro de `dotnet test`.

## 7. Sem Docker

Com PostgreSQL e RabbitMQ locais, aponte os testes para eles e repita o passo 6:

```bash
export FISCAL_TESTS_POSTGRES="Host=localhost;Username=postgres;Password=postgres"
export FISCAL_TESTS_RABBITMQ="amqp://guest:guest@localhost:5672/fiscal-tests"
dotnet test
```

## 8. Validação final

Rode, na raiz, e cole as saídas reais na descrição do PR (`research.md`, R12):

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
dotnet list package --vulnerable --include-transitive
dotnet run tools/rastreabilidade.cs -- --executar-verificacoes
```

Esperado: build sem avisos, testes passando, formatação limpa, nenhuma vulnerabilidade listada e a rastreabilidade com todos os requisitos com evidência e todas as verificações declaradas passando.
