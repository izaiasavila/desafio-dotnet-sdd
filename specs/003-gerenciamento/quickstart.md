# Guia de validação: Gerenciamento de documentos

Como provar, de ponta a ponta, que a feature funciona. Os contratos estão em `contracts/` e o modelo em `data-model.md`.

## Pré-requisitos

- O ambiente da 001 no ar: `docker compose up -d --wait`.
- As chaves da 002 (`specs/002-ingestao/contracts/configuracao.md`), por `user-secrets` ou variáveis de ambiente.
- Um token com os quatro escopos: `dotnet user-jwts create --project src/FiscalDocuments.Api --scope documents:read --scope documents:write --scope documents:delete --scope documents:xml --output token`.

## 1. Enviar os exemplos

```bash
dotnet run --project src/FiscalDocuments.Api --launch-profile http
TOKEN=<o token do pré-requisito>
for f in nfe cte nfse; do
  curl -s -H "Authorization: Bearer $TOKEN" -F "file=@docs/exemplos/$f.xml" http://localhost:5080/api/documents
done
```

Esperado: 201 nos três, ou 200 se já estavam no banco. Anote o `id` da NF-e.

## 2. Listar e filtrar

```bash
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/documents"
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/documents?type=Nfe&issuerUf=PE&issueDateFrom=2026-05-10&issueDateTo=2026-05-10"
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/documents?recipient=987.654.321-00"
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/documents?pageSize=0"
```

Esperado: a lista com o total, o filtro devolvendo só os documentos que combinam, o CPF sempre mascarado (`***.654.321-**`), e o último pedido com 400 e `errors` sem o valor.

## 3. Detalhe e versão

```bash
curl -i -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/<id>
```

Esperado: 200 com o cabeçalho `ETag`.

## 4. Baixar o XML

```bash
curl -s -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/<id>/xml -o baixado.xml
diff baixado.xml docs/exemplos/nfe.xml && echo idêntico
```

## 5. Alterar o status

```bash
curl -i -X PATCH -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' -H 'If-Match: "<etag>"' -d '{"status":"Reviewed"}' http://localhost:5080/api/documents/<id>
```

Esperado: 200 com `ETag` novo. Repetir o mesmo pedido: 412. Sem `If-Match`: 428. Alterar de novo com o `ETag` novo: 422.

## 6. Excluir

```bash
curl -i -X DELETE -H "Authorization: Bearer $TOKEN" http://localhost:5080/api/documents/<id>
```

Esperado: 204, e repetir também. O detalhe e o XML respondem 410, a lista não traz o documento, e reenviar `docs/exemplos/nfe.xml` responde 409.

## 7. Validação final

```bash
dotnet build
dotnet test
dotnet format --verify-no-changes
dotnet list package --vulnerable --include-transitive
dotnet run tools/rastreabilidade.cs -- --executar-verificacoes
```

Esperado: build sem avisos, testes passando (inclusive a concorrência de `PATCH` com `PATCH` e de `PATCH` com `DELETE`, em 20 repetições), formatação limpa, nenhum pacote vulnerável e todos os requisitos com evidência.
