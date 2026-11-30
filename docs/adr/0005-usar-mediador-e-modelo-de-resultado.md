# 5. Usar mediador e modelo de resultado nos casos de uso

Data: 2026-11-30

## Status

Aceito na 001, com dois ajustes: o erro de limite excedido (429) entra na tabela, e o log por caso de uso sai daqui. Ele volta numa feature que tenha um requisito de log. A 002 acrescentou arquivo grande demais (413) e tipo de pedido não aceito (415).

## Contexto

Cada operação da API e do Worker é um caso de uso: receber, listar, detalhar, baixar o XML, alterar, excluir, somar no resumo e consultar o resumo. Os erros esperados precisam virar a mesma resposta HTTP em qualquer endpoint.

## Decisão

Usar o MediatR 12.5.0, a última versão com licença Apache-2.0. A partir da 13, o MediatR pede chave de licença em produção. Cada caso de uso é um comando ou uma consulta com um handler `sealed`.

O handler devolve um resultado com o valor ou um erro tipado. Cada tipo de erro corresponde a um status só, e um único mapeamento na Api faz a tradução (ADR 16):

| Erro | Status |
|---|---|
| pedido mal formado | 400 |
| não encontrado | 404 |
| excluído | 410 |
| conflito | 409 |
| versão antiga | 412 |
| conteúdo não aceito | 422 |
| precondição ausente | 428 |
| limite excedido | 429 |
| arquivo grande demais | 413 |
| tipo de pedido não aceito | 415 |

Exceção fica para o inesperado.

## Consequências

O endpoint não decide status HTTP caso a caso, e um erro novo pede uma linha no mapeamento.

Para achar quem trata um comando é preciso procurar pelo tipo dele.

A versão 12.5.0 não recebe novidades. Subir para a 13 pede a chave de licença.
