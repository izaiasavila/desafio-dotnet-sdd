# 20. Expor health checks

Data: 2026-11-30

## Status

Aceito para a API na 001 e para o Worker na 004. A porta do Worker é `Worker:Health:Port` (5090 por padrão). O pronto do Worker testa o banco, com o limite de 3 segundos, e se a conexão com o RabbitMQ está aberta, sem tentar conectar. O código dos endpoints é o mesmo da API, em `FiscalDocuments.Infrastructure.Health`.

## Contexto

Docker e Kubernetes reiniciam um processo travado e tiram do balanceador um que perdeu uma dependência. Para isso, cada processo precisa dizer se está vivo e se está pronto.

## Decisão

A API e o Worker expõem `/health/live` e `/health/ready`, anônimos. A resposta é só o estado, `Healthy` ou `Unhealthy`, em texto simples e sem detalhe. Sem o banco, a prontidão responde 503.

- `/health/live` responde 200 enquanto o processo roda, sem testar dependências.
- `/health/ready` da API testa o PostgreSQL, com limite de 3 segundos. A API não depende do RabbitMQ (ADR 9).
- `/health/ready` do Worker testa o PostgreSQL e a conexão com o RabbitMQ.

O Worker usa o host web do ASP.NET Core só para esses dois endpoints, numa porta própria, definida no plano da 004.

## Consequências

O `docker-compose.yml` usa os health checks para ordenar a subida.

O Worker passa a referenciar o framework do ASP.NET Core, sem pacote a mais.
