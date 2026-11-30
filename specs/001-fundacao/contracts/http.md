# Contrato HTTP: Fundação

A 001 não expõe endpoint de negócio. Este contrato fixa o que vale para todo endpoint, o que a API já responde e o que os testes provam com endpoints de prova.

## Rotas da API

| Rota | Autenticação | Resposta |
|---|---|---|
| `GET /health/live` | anônima | 200 enquanto o processo roda. Corpo `Healthy` |
| `GET /health/ready` | anônima | 200 `Healthy` com o banco disponível. 503 `Unhealthy` sem ele ou se passar de 3 s |
| `GET /openapi/v1.json` | anônima, só em desenvolvimento | documento OpenAPI com o esquema Bearer |
| `GET /scalar` | anônima, só em desenvolvimento | tela de navegação |
| `/api/**` | token com o escopo exigido | definido por cada feature |

Fora do desenvolvimento, `/openapi/v1.json` e `/scalar` respondem 404 em ProblemDetails.

Os corpos de saúde são texto simples e nunca citam o motivo da falha.

## Autenticação e autorização

- Cabeçalho `Authorization: Bearer <token>`.
- Sem token, token expirado, assinatura inválida, emissor ou audiência diferentes: 401.
- Token válido sem o escopo exigido: 403.
- Os escopos podem vir em uma claim `scope` com espaços ou em várias claims `scope`. Os dois formatos valem.
- Todo endpoint em `/api` declara um dos quatro escopos (`documents:read`, `documents:write`, `documents:delete`, `documents:xml`). Um endpoint sem escopo em `/api` quebra o teste de rastreio.

## Formato de erro

Toda resposta de erro do pipeline tem `Content-Type: application/problem+json` e o corpo descrito em [data-model.md](../data-model.md). Exemplo de 403:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

Exemplo de 400 de campos:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": { "pageSize": ["Deve estar entre 1 e 100."] },
  "code": "consulta.invalida",
  "traceId": "00-…-00"
}
```

O campo `code` existe só nos erros esperados dos casos de uso (ADR 5). Os erros do framework (401, 403, 404 do roteador) e o 500 não o trazem.

Exemplo de 500, sem `detail`:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500,
  "traceId": "00-…-00"
}
```

## Mapeamento de erro para status

| Tipo de erro | Status | Provado na |
|---|---|---|
| pedido mal formado | 400 | 001 |
| não autenticado | 401 | 001 |
| sem escopo | 403 | 001 |
| não encontrado | 404 | 001 |
| conflito | 409 | 001 |
| excluído | 410 | 001 |
| versão antiga | 412 | 001 |
| arquivo grande demais | 413 | 002 |
| tipo de conteúdo não aceito | 415 | 002 |
| conteúdo não aceito | 422 | 001 |
| precondição ausente | 428 | 001 |
| limite excedido | 429 | 001, só o formato |
| falha inesperada | 500 | 001 |

## Endpoints de prova (só nos testes)

Registrados pelos testes de integração na DI, dentro de `/api/probe`:

| Rota | Escopo | Faz |
|---|---|---|
| `GET /api/probe/read` | `documents:read` | devolve 200 |
| `GET /api/probe/write` | `documents:write` | devolve 200 |
| `GET /api/probe/error/{tipo}` | `documents:read` | devolve o erro do tipo pedido pelo mapeamento |
| `GET /api/probe/crash` | `documents:read` | lança uma exceção |
| `GET /api/probe/unscoped` | nenhum, de propósito | existe só no teste que prova que a suíte pega endpoint sem escopo |
