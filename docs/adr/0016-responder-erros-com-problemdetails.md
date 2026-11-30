# 16. Responder erros com ProblemDetails

Data: 2026-11-30

## Status

Aceito

## Contexto

Quem integra precisa de um formato de erro só, com o motivo. Sem cuidado, um valor fora do limite (UF desconhecida, CPF/CNPJ com tamanho errado, valor maior que a coluna) chega ao banco e volta como 500, e o ASP.NET Core responde 401, 403 e 429 sem corpo.

## Decisão

Toda resposta de erro usa ProblemDetails (RFC 9457), com `traceId`, inclusive 401, 403, 404, 410, 413, 415, 429 e 500, e inclusive as que o ASP.NET Core e o Kestrel geram sozinhos. O 500 não traz detalhe interno. O limite de tamanho do envio vale para o arquivo, e o corpo multipart tem folga para o envelope, para um arquivo no limite não receber 413.

A fronteira entre 400 e 422:

- 400: o pedido está mal formado (parâmetro de consulta com formato errado, `pageSize` fora do limite, corpo do `PATCH` ilegível), com `errors` por campo;
- 422: o pedido é legível, mas o conteúdo não é aceito (XML inválido, modelo fiscal não aceito, campo do XML fora do formato, transição de status inválida).

Todo limite de coluna é conferido antes de gravar: UF na lista das 27, CPF e CNPJ no formato, valor dentro do formato do leiaute (`docs/arquitetura.md`, seção "Regras fiscais"). Nenhum dado de entrada chega ao banco sem passar pelo domínio.

Um handler global na Api trata as exceções inesperadas, e o mapeamento do ADR 5 trata os erros esperados, com um tipo de erro para o 400 e outro para o 422.

## Consequências

Quem integra trata um formato de erro só.

Um teste de integração para cada código de erro confere o corpo.
