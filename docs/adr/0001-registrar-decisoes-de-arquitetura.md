# 1. Registrar decisões de arquitetura

Data: 2026-11-30

## Status

Aceito

## Contexto

As decisões deste projeto precisam ficar registradas com o motivo de cada uma, porque o agente que implementa cada feature lê o desenho antes de planejar e não guarda memória entre sessões.

## Decisão

Usar ADRs no formato de Michael Nygard ([Documenting Architecture Decisions](https://cognitect.com/blog/2011/11/15/documenting-architecture-decisions)), um arquivo por decisão em `docs/adr`, numerado em ordem.

Os ADRs de 1 a 21 foram escritos no passo 000, antes de qualquer código. Os que valem para várias features estão aceitos e resumidos em `docs/arquitetura.md`. Os de uma feature só estão propostos: o plano da feature pode ajustar o detalhe, e o ADR passa a aceito no PR dela. Assim o histórico mostra o que foi decidido antes das features e o que cada feature confirmou ou mudou.

## Consequências

Um ADR novo durante uma feature conta como descoberta: o plano da feature diz por que o desenho não previa o caso, e o estudo de caso registra.

Uma decisão revista não é apagada. O ADR antigo passa a "Substituído por" e aponta para o novo.
