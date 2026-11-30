# 7. Cifrar o XML guardado

Data: 2026-11-30

## Status

Aceito

## Contexto

O XML fiscal traz CPF ou CNPJ, nomes, endereços e itens. CPF, nome e endereço de pessoa física são dados pessoais pela LGPD. O documento precisa ser guardado até a prescrição dos tributos (art. 195 do CTN), e a LGPD permite o tratamento para cumprir obrigação legal (art. 7º, II). O XML assinado precisa ficar inteiro para valer como documento fiscal, então não dá para tirar os dados dele.

## Decisão

Cifrar o XML com AES-256-GCM antes de gravar, numa tabela separada dos dados do documento. A listagem não lê essa tabela.

Cada gravação usa um nonce aleatório de 12 bytes. O id do documento entra como dado associado, então um conteúdo copiado para outro documento não decifra.

Cada conteúdo guarda o `KeyId` da chave que o cifrou. As chaves ficam na configuração, num dicionário de id para chave de 32 bytes, e uma outra entrada diz qual chave cifra os novos. As chaves antigas continuam na configuração enquanto houver conteúdo cifrado com elas. Assim, trocar a chave não obriga a cifrar tudo de novo.

As chaves ficam fora do repositório, no user-secrets em desenvolvimento e em variáveis de ambiente fora dele. A API não sobe sem a chave ativa (ADR 18).

Só o detalhe e o download do XML decifram.

## Consequências

Uma cópia do banco não expõe os XMLs sem as chaves.

Trocar a chave ativa não pede migração. Recifrar os conteúdos antigos para aposentar uma chave fica para depois e não faz parte do escopo.

A chave precisa de backup: sem ela, os XMLs cifrados com ela não podem ser lidos.
