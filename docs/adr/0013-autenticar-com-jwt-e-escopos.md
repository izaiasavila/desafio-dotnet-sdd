# 13. Autenticar com JWT e escopos

Data: 2026-11-30

## Status

Aceito

## Contexto

A API recebe, mostra, altera e exclui documentos fiscais, e o XML inteiro traz CPF, endereço e itens. Cada instalação atende um tenant: um escritório de contabilidade com os documentos de todos os seus clientes.

## Decisão

Exigir token JWT em todo endpoint de `/api`. A API só valida o token, não o emite. A audiência e o emissor são sempre validados.

- Fora de desenvolvimento, o token vem de um provedor de identidade configurado por `Authority`. A API não sobe sem `Authority` e audiência configuradas (ADR 18).
- Em desenvolvimento, o token vem do `dotnet user-jwts`, que guarda a chave de assinatura no user-secrets.

Os escopos vêm na claim `scope`, aceita como texto separado por espaço, que é o que um provedor OAuth emite, ou como várias claims `scope`, que é o que o `user-jwts` gera.

| Escopo | Permite |
|---|---|
| `documents:read` | listar, ver o detalhe e consultar o resumo |
| `documents:write` | enviar e alterar o status |
| `documents:delete` | excluir |
| `documents:xml` | baixar o XML inteiro, único lugar onde sai o CPF completo (ADR 8) |

O download do XML tem escopo próprio porque entrega bem mais que o detalhe. Um sistema pode listar e conferir sem receber CPF, endereços e itens.

A política padrão nega: um endpoint sem política declarada exige autenticação. Cada endpoint de `/api` declara a sua. Um teste percorre os endpoints registrados e falha se algum de `/api` não exigir escopo. Só os health checks e, em desenvolvimento, o OpenAPI e o Scalar são anônimos.

Sem token, 401. Sem o escopo, 403. Os dois em ProblemDetails (ADR 16).

O detalhe e o download do XML registram no log o id do documento e a claim `sub` de quem pediu.

## Consequências

Quem chama a API pede um token ao provedor antes.

Todo usuário com `documents:read` vê todos os documentos da instalação. Vários escritórios na mesma instalação pedem separar os dados por tenant, fora do escopo.
