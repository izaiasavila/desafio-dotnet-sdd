# 20. Expor health checks

Data: 2026-11-30

## Status

Proposto. Direção aprovada no passo 000. O plano da 001 (API) e 004 (Worker) pode ajustar o detalhe, e o ADR passa a Aceito no PR dela.

## Contexto

Docker e Kubernetes reiniciam um processo travado e tiram do balanceador um que perdeu uma dependência. Para isso, cada processo precisa dizer se está vivo e se está pronto.

## Decisão

A API e o Worker expõem `/health/live` e `/health/ready`, anônimos e sem detalhe na resposta.

- `/health/live` responde 200 enquanto o processo roda, sem testar dependências.
- `/health/ready` da API testa o PostgreSQL. A API não depende do RabbitMQ (ADR 9).
- `/health/ready` do Worker testa o PostgreSQL e a conexão com o RabbitMQ.

O Worker usa o host web do ASP.NET Core só para esses dois endpoints, numa porta própria, definida no plano da 004.

## Consequências

O `docker-compose.yml` usa os health checks para ordenar a subida.

O Worker passa a referenciar o framework do ASP.NET Core, sem pacote a mais.
