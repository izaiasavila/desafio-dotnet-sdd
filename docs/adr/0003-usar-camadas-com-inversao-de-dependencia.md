# 3. Usar camadas com inversão de dependência

Data: 2026-11-30

## Status

Aceito

## Contexto

A API recebe e consulta documentos. Um segundo processo publica os eventos e monta o resumo diário. Os dois usam o mesmo modelo de documento e o mesmo banco, e as regras do modelo precisam ser testadas sem banco nem fila.

## Decisão

Separar a solução em cinco projetos de produção:

| Projeto | Responsabilidade | Depende de |
|---|---|---|
| `FiscalDocuments.Domain` | entidades, value objects e regras | nada |
| `FiscalDocuments.Application` | casos de uso, interfaces das portas, modelo de resultado | Domain |
| `FiscalDocuments.Infrastructure` | EF Core, leitor de XML, cifra, HMAC, RabbitMQ | Application, Domain |
| `FiscalDocuments.Api` | endpoints, autenticação, erros HTTP, health checks | Application, Infrastructure (só na composição) |
| `FiscalDocuments.Worker` | publicação do outbox, consumo do evento, limpeza | Application, Infrastructure (só na composição) |

A Application define as interfaces de que precisa, e a Infrastructure as implementa. A Application não referencia ASP.NET Core, Npgsql, EF Core nem RabbitMQ.

A Infrastructure se registra por assunto (banco, proteção do XML, mensageria). Cada processo carrega só o que usa: a API não registra o RabbitMQ.

A API usa Minimal APIs, agrupadas por recurso.

## Consequências

Os testes do Domain e da Application rodam em memória.

Testes de arquitetura com NetArchTest conferem a direção das dependências, as bibliotecas proibidas na Application e no Domain e as convenções dos handlers.

Uma funcionalidade nova costuma passar por três ou quatro projetos.
