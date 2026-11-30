# 17. Limitar os envios por cliente

Data: 2026-11-30

## Status

Proposto. Direção aprovada no passo 000. O plano da 002 pode ajustar o detalhe, e o ADR passa a Aceito no PR dela.

## Contexto

Cada envio lê o XML, cifra e grava documento e evento. Um sistema com defeito reenviando o mesmo lote sem parar ocupa o banco, e os outros clientes ficam lentos.

## Decisão

Limitar o envio por cliente, identificado pela claim `sub`, em janela fixa de um minuto. O limite fica na configuração, com 100 como padrão (ADR 18). Acima dele, 429 em ProblemDetails com `Retry-After`. As consultas não têm limite.

## Consequências

O cliente acima do limite recebe 429 antes de chegar ao banco, e os outros seguem.

A janela fixa deixa passar até o dobro do limite na virada do minuto.

Cada instância da API conta os próprios envios. Um limite único entre instâncias pede um contador compartilhado, fora do escopo.
