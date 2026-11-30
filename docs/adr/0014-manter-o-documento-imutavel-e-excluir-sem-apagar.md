# 14. Manter o documento imutável e excluir sem apagar

Data: 2026-11-30

## Status

Proposto. Direção aprovada no passo 000. O plano da 003 pode ajustar o detalhe, e o ADR passa a Aceito no PR dela.

## Contexto

O enunciado pede atualizar e excluir documentos (R4). Os dados de um documento vêm do XML autorizado e não mudam depois de emitido: a correção se faz com carta de correção, cancelamento ou outro documento. O XML precisa ser guardado pelo prazo legal, e o resumo já somou o documento.

## Decisão

Os dados fiscais não mudam depois da gravação. A atualização mexe só no status interno, com uma transição só, `Received` → `Reviewed`, validada no domínio. Outra transição responde 422.

O `PATCH` exige `If-Match` com o `ETag` que o detalhe devolve. A versão é a coluna de sistema `xmin` do PostgreSQL, usada pelo EF Core como token de concorrência. Sem `If-Match`, 428. Com versão antiga, 412.

A exclusão grava a data da exclusão, sem apagar a linha nem o XML. A listagem não mostra excluídos, o detalhe e o XML de um excluído respondem 410, e excluir de novo responde 204.

O `DELETE` aceita `If-Match` opcional. Com ele, versão antiga responde 412. Sem ele, a exclusão vale para o documento como estiver, porque só grava a data e não sobrescreve o status. Um `PATCH` que leu a versão de antes da exclusão recebe 412 ou 410.

## Consequências

Reenviar um documento excluído responde 409 e não desfaz a exclusão (ADR 6).

O resumo continua contando o excluído (ADR 11).

Testes de concorrência cobrem `PATCH` com `PATCH` e `PATCH` com `DELETE`.
