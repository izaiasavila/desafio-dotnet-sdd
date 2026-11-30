# Contrato HTTP: mudanças da 005

A 005 não cria endpoint. Ela corrige três pontos do contrato já publicado e registra a mudança nos contratos da 002, da 003 e da 004.

## Envio: tipo de mídia (`POST /api/documents`)

Muda a linha `415` do contrato da 002.

| Situação | Status | `code` |
|---|---|---|
| tipo de mídia que não é `multipart/form-data`: `application/x-www-form-urlencoded`, `multipart/mixed`, `application/json`, `text/plain` ou sem tipo | 415 | `envio.nao_multipart` |
| `multipart/form-data` com parâmetros (`boundary`, `charset`), em qualquer caixa | segue o fluxo normal | |

A verificação continua sendo a primeira depois da autenticação, do escopo e do limite de envios. Nada é gravado nem lido do corpo.

## Envio: descrição no OpenAPI

O documento `/openapi/v1.json` (só em desenvolvimento) declara no `POST /api/documents`:

| Parte | Conteúdo |
|---|---|
| `requestBody` | obrigatório, `multipart/form-data`, objeto com a propriedade obrigatória `file` (`string`, formato `binary`) |
| 201 | corpo `{ id, type, accessKey, created }`, cabeçalho `Location` |
| 200 | o mesmo corpo, sem `Location` |
| 400, 401, 403, 409, 413, 415, 422 | ProblemDetails |
| 429 | ProblemDetails, cabeçalho `Retry-After` |

## Consultas: parâmetro desconhecido (`GET /api/documents`, `GET /api/summaries`)

Acrescenta uma linha de erro aos contratos da 003 e da 004.

| Situação | Status | `code` |
|---|---|---|
| a consulta traz um nome fora dos parâmetros do contrato | 400 | `consulta.parametro_desconhecido` |

Parâmetros do contrato: na lista, `page`, `pageSize`, `type`, `issuerUf`, `issueDateFrom`, `issueDateTo`, `issuer`, `recipient` e `accessKey`; no resumo, `date` e `issuerUf`. A comparação do nome não diferencia caixa.

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "A consulta traz um parâmetro que o contrato não tem.",
  "code": "consulta.parametro_desconhecido",
  "traceId": "00-…-00"
}
```

A resposta não traz o nome nem o valor do parâmetro. A verificação vem depois da autenticação e do escopo (401 e 403 primeiro) e antes da validação dos valores. O detalhe, o download, a alteração e a exclusão não têm parâmetros de consulta e ficam fora da regra.
