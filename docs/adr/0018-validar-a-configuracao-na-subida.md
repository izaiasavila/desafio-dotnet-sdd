# 18. Validar a configuração na subida

Data: 2026-11-30

## Status

Aceito na 001.

## Contexto

Alguns valores dependem do ambiente: conexões, chaves, limite de envios, esperas do retry, retenção do outbox. Outros fazem parte do contrato com quem usa o sistema: tamanho máximo do arquivo, tamanho máximo da página, nomes das filas, escopos.

## Decisão

Os ajustes de ambiente ficam no `appsettings.json` do processo que os usa, uma seção por assunto, lida por uma classe de opções com um validador. O processo lê e valida as opções no começo da subida, antes de tocar no banco, e não sobe com valor faltando ou inválido. A mensagem cita a chave e a regra, nunca o valor. Cada feature acrescenta as opções que usa; a 001 valida só o banco e o token (emissor, audiência e, fora de desenvolvimento, a autoridade).

Segredos (chaves de cifra e de HMAC, senhas) ficam fora do repositório (ADR 7, ADR 8). A única exceção é a credencial padrão do PostgreSQL e do RabbitMQ dos contêineres locais descartáveis, que pode ficar no `appsettings.Development.json` e no `docker-compose.yml`.

O contrato fica em constantes no código.

## Consequências

O erro de configuração aparece na subida, com o nome da chave, e não na primeira requisição.

Um ajuste novo pede a classe de opções, a seção no `appsettings.json` e a linha na tabela de configuração do README, que é onde quem roda o sistema procura.
