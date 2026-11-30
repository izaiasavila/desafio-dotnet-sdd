# 8. Proteger o CPF com HMAC e forma mascarada

Data: 2026-11-30

## Status

Aceito

## Contexto

A listagem filtra pelo CPF ou CNPJ do emitente e do destinatário (R4). Com o XML cifrado (ADR 7), essas colunas seriam o único lugar do banco com CPF em claro. A chave de acesso também pode trazer CPF: a NF-e e o CT-e de emitente pessoa física carregam o CPF no lugar do CNPJ, e a chave da NFS-e traz a inscrição federal do emitente. CNPJ identifica empresa e não é dado pessoal.

## Decisão

No banco, fora do XML cifrado, o CPF existe só de duas formas:

- o HMAC-SHA256 do número normalizado, com uma chave própria, separada da chave de cifra, para busca exata e unicidade;
- a forma mascarada, `***.456.789-**`, o formato usado pela CGU.

Toda informação que pode conter CPF segue o mesmo par, HMAC e exibição: o CPF/CNPJ do emitente, o do segundo participante e a chave de acesso. A exibição guarda o CNPJ ou a chave em claro, e o CPF ou a chave que contém CPF mascarados. A busca calcula o HMAC do valor pedido e compara, para CPF e CNPJ, sem dois caminhos.

Se a chave contém CPF, isso se decide pela própria chave, com a regra de `docs/arquitetura.md`, seção "CPF dentro da chave". Na dúvida, a chave é mascarada.

A API mostra o CPF e a chave só mascarados, na listagem e no detalhe. O CPF inteiro sai só no download do XML, que exige o escopo `documents:xml` (ADR 13). O arquivo baixado se chama `<id>.xml`, sem a chave.

O CPF/CNPJ é normalizado (sem pontuação, letras em maiúsculas) na gravação e no filtro. Assim, `11.222.333/0001-81` e `11222333000181` acham o mesmo documento.

## Consequências

Uma cópia do banco sem as chaves não mostra nenhum CPF.

O HMAC permite só igualdade. Não há busca por prefixo de CPF.

Quem precisa conferir o CPF inteiro precisa do escopo `documents:xml`.

Trocar a chave do HMAC exige recalcular todos os HMACs a partir dos XMLs decifrados, o que fica fora do escopo.

Custa uma chave a mais na configuração e um HMAC por campo protegido.
