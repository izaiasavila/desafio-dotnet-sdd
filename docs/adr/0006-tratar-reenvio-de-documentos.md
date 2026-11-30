# 6. Tratar o reenvio de documentos

Data: 2026-11-30

## Status

Aceito na 002, sem mudar a decisão. A linha da chave de documento excluído só passa a valer quando a exclusão existir, na 003: até lá nenhum documento é excluído. O teste com dez envios simultâneos, repetido 20 vezes, confirmou uma linha, um conteúdo e um evento.

## Contexto

O mesmo XML pode chegar mais de uma vez, quando o cliente repete o envio depois de um timeout ou quando dois sistemas mandam o mesmo arquivo (R7). Também pode chegar um XML diferente com uma chave de acesso que já existe. Um documento autorizado não muda depois de emitido, então dois conteúdos para a mesma chave indicam que um deles não é o oficial.

## Decisão

Identificar o documento pelo tipo e pela chave de acesso, e o conteúdo pelo SHA-256 dos bytes recebidos.

| Situação | Resposta | Grava |
|---|---|---|
| Chave nova | 201, com `Location` | documento, XML cifrado e evento |
| Chave existente, mesmo SHA-256 | 200, com o mesmo id | nada |
| Chave existente, SHA-256 diferente | 409 | nada |
| Chave de documento excluído, qualquer conteúdo | 409 | nada |

A unicidade é garantida no banco, pelo tipo e pelo HMAC da chave de acesso (ADR 8). O caso de uso procura a chave antes de gravar. Se dois envios chegam juntos e o segundo esbarra na unicidade, ele procura de novo e segue a mesma tabela. Um teste com envios simultâneos confere que fica uma linha e um evento.

## Consequências

Reenviar o mesmo arquivo é seguro: o cliente recebe o mesmo id e nada se duplica.

O hash é dos bytes. O mesmo documento salvo com outra indentação recebe 409.

Reenviar um documento excluído não o restaura.
