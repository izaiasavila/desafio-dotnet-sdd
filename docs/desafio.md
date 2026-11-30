# Desafio técnico: Dev Sênior .NET

Enunciado como foi recebido. Os identificadores (R1 a R9, O1, O2, E1 a E5) foram acrescentados para rastrear cada item nas especificações e nos testes. O texto de cada item não foi alterado.

Você deverá criar, em até 48h, uma API em .NET (ASP.NET Core) que:

| Id | Requisito |
|---|---|
| R1 | Receba arquivos XML fiscais (NFe, CTe ou NFSe). |
| R2 | Armazene os dados conforme achar melhor — escolha entre SQL e/ou MongoDB e justifique no README. |
| R3 | Publique um evento no RabbitMQ a cada documento processado e crie um consumidor que faça algo útil com ele (por exemplo: criar um resumo, atualizar um índice de pesquisa ou logar em outra tabela/coleção). |
| R4 | Exponha endpoints REST para: listar documentos com paginação e filtros (por exemplo: por data e CNPJ/UF); consultar detalhes de um documento específico; atualizar um documento existente; excluir documentos. Todos seguindo boas práticas de performance, segurança e design de APIs. |
| R5 | Implemente testes unitários e de integração usando NUnit (pode usar FluentAssertions ou outra biblioteca similar). |
| R6 | Mostre boas práticas com dados sensíveis. |
| R7 | Garanta idempotência: não insira dados duplicados ao receber o mesmo XML mais de uma vez e trate reprocessamentos de forma segura. |
| R8 | Implemente resiliência no consumo do RabbitMQ: trate falhas e implemente retries com backoff ou outra estratégia para garantir confiabilidade. |
| R9 | Forneça documentação mínima da API (pode ser via Swagger ou README com exemplos de requisições e respostas). |

## Opcionais (valem pontos extras)

| Id | Requisito |
|---|---|
| O1 | Criar um teste de carga simples para medir desempenho da ingestão e das consultas (pode ser usando NBomber, k6 ou outra ferramenta). |
| O2 | Adicionar algum nível de teste de arquitetura (ex.: garantir separação de camadas, uso de padrões, restrições de dependências). |

## Entrega

| Id | Requisito |
|---|---|
| E1 | Enviar link de repositório público com instruções simples para rodar localmente (sem Docker obrigatório). |
| E2 | README com: como rodar a aplicação e testes. |
| E3 | README com: decisões de arquitetura/modelagem. |
| E4 | README com: como tratou dados sensíveis. |
| E5 | README com: possíveis melhorias se tivesse mais tempo. |
