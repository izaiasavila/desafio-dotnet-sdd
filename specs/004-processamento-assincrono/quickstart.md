# Guia de validação: Processamento assíncrono dos documentos

Como provar, de ponta a ponta, que a feature funciona. Os contratos estão em `contracts/` e o modelo em `data-model.md`.

## Pré-requisitos

- O ambiente da 001 no ar, com o RabbitMQ: `docker compose up -d --wait`.
- As chaves da 002 para a API (por `user-secrets` ou variáveis de ambiente). O Worker não precisa delas.
- Um token com o escopo de leitura e o de escrita: `dotnet user-jwts create --project src/FiscalDocuments.Api --scope documents:read --scope documents:write --output token`.

## 1. Enviar com o Worker parado

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
TOKEN=<o token do pré-requisito>
for f in nfe cte nfse; do
  curl -s -o /dev/null -w "$f: %{http_code}\n" -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/$f.xml" http://localhost:5080/api/documents
done
docker compose exec postgres psql -U postgres -d fiscal_documents -c 'select type, sent_at from outbox_messages order by created_at desc limit 3'
```

Esperado: 201 (ou 200 se já existiam) e os eventos pendentes, com `sent_at` nulo. O envio funciona sem o Worker.

## 2. Ligar o Worker

```bash
dotnet run --project src/FiscalDocuments.Worker
curl -s -w " %{http_code}\n" http://localhost:5090/health/live
curl -s -w " %{http_code}\n" http://localhost:5090/health/ready
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/summaries?date=2026-05-10"
docker compose exec postgres psql -U postgres -d fiscal_documents -c 'select count(*) filter (where sent_at is null) as pendentes from outbox_messages'
```

Esperado: `Healthy 200` nos dois endereços, o resumo do dia com os documentos dos exemplos e nenhum evento pendente.

## 3. Idempotência

Publique de novo um evento já somado (painel do RabbitMQ em `http://localhost:15672`, exchange `documents.events`, chave `document.received`, com o corpo de um evento) e consulte o resumo: a contagem não muda.

## 4. Mensagem fora do contrato

No painel, publique `{"cpf":"12345678909"}` na exchange `documents.events` com a chave `document.received`. Esperado: uma mensagem sem corpo em `documents.summary.rejected`, com `x-reject-reason` = `campo_a_mais`, e nada de CPF em fila nem em log.

## 5. Broker fora do ar

```bash
docker compose stop rabbitmq
curl -s -w " %{http_code}\n" http://localhost:5090/health/ready
curl -s -w " %{http_code}\n" http://localhost:5090/health/live
docker compose start rabbitmq
```

Esperado: `/ready` responde 503 e `/live` responde 200. Depois do `start`, o Worker volta sozinho e `/ready` responde 200.

## 6. Reprocessar

Com mensagens em `documents.summary.error` (provoque uma falha com o banco parado e esperas curtas), rode `dotnet run --project src/FiscalDocuments.Worker -- reprocess-errors`. Esperado: a fila `error` esvazia, as mensagens `rejected` ficam onde estão e o resumo soma uma vez só.

## 7. Validação final

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
dotnet list package --vulnerable --include-transitive
dotnet run tools/rastreabilidade.cs -- --executar-verificacoes
```

Esperado: build sem avisos, testes passando (inclusive a concorrência e as quedas do broker), formatação limpa, nenhum pacote vulnerável e todos os requisitos com evidência.
