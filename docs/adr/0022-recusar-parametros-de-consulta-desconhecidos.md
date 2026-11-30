# 22. Recusar parâmetros de consulta desconhecidos

Data: 2026-11-30

## Status

Aceito na 005.

## Contexto

A listagem e o resumo ignoravam um parâmetro de consulta que o contrato não tem. Quem escrevia `uf=PE` no lugar de `issuerUf=PE` recebia 200 com a lista sem o filtro, e achava que o filtro tinha valido. A revisão externa da 004 apontou o problema (intervenção 24).

## Decisão

Todo endpoint com parâmetros de consulta recusa um nome fora do contrato com 400 e o código `consulta.parametro_desconhecido`, em ProblemDetails (ADR 16). A comparação do nome não diferencia caixa, como o binding do ASP.NET. A resposta tem uma mensagem fixa e não repete o nome nem o valor do parâmetro, porque um nome colado por engano pode ser um CPF ou outro dado pessoal.

A verificação vem depois da autenticação e do escopo (401 e 403 primeiro) e antes da validação dos valores. Ela vale hoje para `GET /api/documents` e `GET /api/summaries`; os outros endpoints não têm consulta. Um endpoint novo com consulta registra o filtro com os nomes do contrato.

## Consequências

Um cliente que mandava um nome errado e recebia 200 passa a receber 400. É uma mudança de contrato deliberada, registrada nos contratos da 003 e da 004.

Um parâmetro novo no contrato passa a exigir a mudança da lista de nomes do endpoint, e o teste do contrato falha se alguém esquecer.

Parâmetro repetido (`type=Nfe&type=Cte`) fica fora desta regra e segue como antes.
