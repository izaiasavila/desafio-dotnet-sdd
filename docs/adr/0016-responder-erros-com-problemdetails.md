# 16. Responder erros com ProblemDetails

Data: 2026-11-30

## Status

Aceito

## Contexto

Quem integra precisa de um formato de erro só, com o motivo. Sem cuidado, um valor fora do limite (UF desconhecida, CPF/CNPJ com tamanho errado, valor maior que a coluna) chega ao banco e volta como 500, e o ASP.NET Core responde 401, 403 e 429 sem corpo.

## Decisão

Toda resposta de erro que passa pelo pipeline da API usa ProblemDetails (RFC 9457), com `traceId`: 400, 401, 403, 404, 409, 410, 412, 413, 415, 422, 428, 429 e 500, inclusive as que o ASP.NET Core gera sozinho, como 401, 403 e 429. O 500 não traz detalhe interno.

O Kestrel rejeita algumas requisições antes do pipeline (linha de requisição mal formada, cabeçalhos grandes demais) e responde sem passar pela aplicação. Essas ficam fora da garantia.

O 413 do arquivo é conferido pela aplicação, no tamanho do campo `file`, e sai em ProblemDetails. O limite do corpo no servidor tem folga para o envelope multipart, para um arquivo dentro do limite nunca ser barrado antes.

A fronteira entre 400 e 422:

- 400: o pedido está mal formado (parâmetro de consulta com formato errado, `pageSize` fora do limite, corpo do `PATCH` ilegível), com `errors` por campo;
- 422: o pedido é legível, mas o conteúdo não é aceito (XML inválido, modelo fiscal não aceito, campo do XML fora do formato, transição de status inválida).

Todo limite de coluna é conferido antes de gravar: UF na lista das 27, CPF e CNPJ no formato, valor dentro do formato do leiaute (`docs/arquitetura.md`, seção "Regras fiscais"). Nenhum dado de entrada chega ao banco sem passar pelo domínio.

Um handler global na Api trata as exceções inesperadas, e o mapeamento do ADR 5 trata os erros esperados, com um tipo de erro para o 400 e outro para o 422.

## Consequências

Quem integra trata um formato de erro só.

Um teste de integração para cada código de erro confere o corpo.
