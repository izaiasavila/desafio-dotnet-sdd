# 18. Validar a configuração na subida

Data: 2026-11-30

## Status

Proposto. Direção aprovada no passo 000. O plano da 001 pode ajustar o detalhe, e o ADR passa a Aceito no PR dela.

## Contexto

Alguns valores dependem do ambiente: conexões, chaves, limite de envios, esperas do retry, retenção do outbox. Outros fazem parte do contrato com quem usa o sistema: tamanho máximo do arquivo, tamanho máximo da página, nomes das filas, escopos.

## Decisão

Os ajustes de ambiente ficam no `appsettings.json` do processo que os usa, com segredos fora do repositório (ADR 7, ADR 8), uma seção por assunto, lida por uma classe de opções com `ValidateOnStart`. O processo não sobe com valor faltando ou inválido: chave de cifra ausente ou com tamanho errado, `ActiveKeyId` fora do dicionário, limite zero, espera negativa.

O contrato fica em constantes no código.

## Consequências

O erro de configuração aparece na subida, com o nome da chave, e não na primeira requisição.

Um ajuste novo pede a classe de opções, a seção no `appsettings.json` e a linha na tabela de configuração do README, que é onde quem roda o sistema procura.
