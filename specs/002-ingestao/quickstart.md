# Guia de validação: Ingestão de documentos

Como provar, de ponta a ponta, que a feature funciona. Os contratos estão em `contracts/` e o modelo em `data-model.md`.

## Pré-requisitos

- O ambiente da 001 no ar: `docker compose up -d --wait`.
- As chaves no `user-secrets` (`contracts/configuracao.md`, seção Desenvolvimento).
- Um token de desenvolvimento com o escopo de escrita: `dotnet user-jwts create --project src/FiscalDocuments.Api --scope documents:write --output token`.

## 1. A API não sobe sem as chaves

Apague uma das três chaves do `user-secrets` e rode a API. Ela termina em até 10 segundos com `Configuração inválida: Encryption:IndexKey: ausente` (ou a chave que faltar). Reponha a chave.

## 2. Enviar os três exemplos

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
TOKEN=<o token do pré-requisito>
for f in nfe cte nfse; do
  curl -i -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/$f.xml" http://localhost:5080/api/documents
done
```

Esperado: 201 com `Location` e `created: true` nos três.

## 3. Reenviar

Repita o comando de um dos exemplos. Esperado: 200, o mesmo `id` e `created: false`.

## 4. Conferir o que foi gravado

```bash
docker compose exec postgres psql -U postgres -d fiscal_documents -c '\dt'
docker compose exec postgres psql -U postgres -d fiscal_documents -c 'select type, access_key, issuer_document, recipient_document, status from documents'
docker compose exec postgres psql -U postgres -d fiscal_documents -c 'select document_id, key_id, length(ciphertext) from document_contents'
docker compose exec postgres psql -U postgres -d fiscal_documents -c 'select type, payload, sent_at from outbox_messages'
```

Esperado: três tabelas novas, um evento por documento com `sent_at` nulo, e nenhum CPF em claro nas colunas. O `ciphertext` não é um XML legível.

## 5. Erros

```bash
curl -i -H "Authorization: Bearer $TOKEN" -F "file=@README.md" http://localhost:5080/api/documents      # 422 xml.malformado
curl -i -H "Authorization: Bearer $TOKEN" -d '{}' -H 'Content-Type: application/json' http://localhost:5080/api/documents   # 415
curl -i -H "Authorization: Bearer $TOKEN" -F "outro=@docs/exemplos/nfe.xml" http://localhost:5080/api/documents              # 400
```

## 6. Limite de envios

Com `RateLimiting__UploadsPerMinute=3` na variável de ambiente, envie quatro vezes seguidas. O quarto responde 429 com `Retry-After`.

## 7. Validação final

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
dotnet list package --vulnerable --include-transitive
dotnet run tools/rastreabilidade.cs -- --executar-verificacoes
```

Esperado: build sem avisos, testes passando (inclusive a concorrência de 10 envios simultâneos em 20 repetições), formatação limpa, nenhum pacote vulnerável e todos os requisitos com evidência.
