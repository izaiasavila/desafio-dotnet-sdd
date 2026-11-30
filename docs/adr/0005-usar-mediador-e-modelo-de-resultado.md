# 5. Usar mediador e modelo de resultado nos casos de uso

Data: 2026-11-30

## Status

Proposto. Direção aprovada no passo 000. O plano da 001 pode ajustar o detalhe, e o ADR passa a Aceito no PR dela.

## Contexto

Cada operação da API e do Worker é um caso de uso: receber, listar, detalhar, baixar o XML, alterar, excluir, somar no resumo e consultar o resumo. Todos registram log da mesma forma. Os erros esperados precisam virar a mesma resposta HTTP em qualquer endpoint.

## Decisão

Usar o MediatR 12.5.0, a última versão com licença Apache-2.0. A partir da 13, o MediatR pede chave de licença em produção. Cada caso de uso é um comando ou uma consulta com um handler `sealed`. O log de entrada, saída e duração fica num behavior.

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

Exceção fica para o inesperado.

## Consequências

Um caso de uso novo já recebe log sem código a mais.

O endpoint não decide status HTTP caso a caso, e um erro novo pede uma linha no mapeamento.

Para achar quem trata um comando é preciso procurar pelo tipo dele.

A versão 12.5.0 não recebe novidades. Subir para a 13 pede a chave de licença.
