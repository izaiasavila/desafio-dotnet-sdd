# Contrato HTTP: Processamento assíncrono dos documentos

Um endpoint novo na API e dois no Worker. Os erros seguem o formato único da 001 (`specs/001-fundacao/contracts/http.md`), com o campo `code`.

## `GET /api/summaries` (Api)

Escopo: `documents:read`. Parâmetro de consulta:

| Parâmetro | Regra |
|---|---|
| `date` | obrigatório, `AAAA-MM-DD`, data real. É a data local da emissão (ADR 15) |
| `issuerUf` | opcional, uma das 27 UFs. Limita as linhas e o total a essa UF |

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

`items` vem ordenado por tipo e depois por UF. Um dia sem documentos responde 200 com `items` vazio e `totalCount` e `totalAmount` zero. Uma data muito antiga ou muito futura também. O resumo conta documentos recebidos naquele dia, inclusive os excluídos depois. A resposta não tem dado pessoal e leva `Cache-Control: private`. O valor de cada linha e do dia vai até 26 inteiros e 2 decimais, exato no JSON.

Não há compromisso de compatibilidade com outra implementação do desafio: os nomes e o formato são estes.

| Situação | Status | `code` |
|---|---|---|
| sem token | 401 | |
| sem o escopo de leitura | 403 | |
| `date` ausente ou fora do formato, ou `issuerUf` fora das 27 UFs | 400, com `errors` por parâmetro, sem o valor | `consulta.parametro_invalido` |

## `GET /health/live` e `GET /health/ready` (Worker)

Anônimos, na porta do Worker (`Worker:Health:Port`, 5090 por padrão). A resposta é só o estado, `Healthy` ou `Unhealthy`, em texto simples, sem detalhe.

| Endereço | O que testa | Resposta |
|---|---|---|
| `/health/live` | nada: o processo está rodando | 200 |
| `/health/ready` | o PostgreSQL (limite de 3 segundos) e a conexão aberta com o RabbitMQ | 200, ou 503 se qualquer um falhar |

Sem o broker na subida, o Worker continua tentando conectar: `/health/live` responde 200 e `/health/ready` responde 503 até a conexão abrir.

### Alterado pela 005

Um parâmetro de consulta fora do contrato responde 400 com o código `consulta.parametro_desconhecido`, sem repetir o nome nem o valor, depois do 401 e do 403 e antes da validação dos valores (ADR 22; `specs/005-qualidade-e-performance/contracts/http.md`). Antes, o parâmetro era ignorado.
