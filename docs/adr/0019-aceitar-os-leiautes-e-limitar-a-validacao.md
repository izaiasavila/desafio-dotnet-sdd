# 19. Aceitar os leiautes e limitar a validação

Data: 2026-11-30

## Status

Aceito

## Contexto

O enunciado pede receber XMLs de NF-e, CT-e e NFS-e (R1). Cada um tem leiaute oficial:

- o leiaute 4.00 da NF-e serve também a NFC-e (modelo 65);
- o CT-e 4.00 tem o CT-e OS (modelo 67) com outra raiz;
- a NFS-e do padrão nacional não tem modelo, e a chave dela tem 50 posições, não 44.

Desde julho de 2026, o CNPJ pode ter letras nas 12 primeiras posições (IN RFB 2.229/2024). Os schemas da NF-e e do CT-e já aceitam esse formato. O schema de produção da NFS-e ainda é numérico, e o de produção restrita já aceita letras.

Validar tudo o que o schema exige pede os XSDs completos, a assinatura e a consulta à SEFAZ. Isso não muda o que a API grava.

## Decisão

Aceitar só três leiautes:

- NF-e modelo 55, raiz `nfeProc`;
- CT-e modelo 57, raiz `cteProc`;
- NFS-e do padrão nacional, raiz `NFSe`.

Outro modelo, outra raiz e XML de evento fiscal respondem 422. Caminhos e formatos estão em `docs/arquitetura.md`, seção "Regras fiscais".

A validação confere:

- XML bem formado, sem DTD e sem resolução externa, até 1 MiB;
- raiz e namespace;
- modelo (55 ou 57) onde ele existe;
- formato da chave de acesso por tipo, aceitando o CNPJ alfanumérico;
- presença e formato de cada campo que a API grava.

Não confere: o XSD inteiro, a assinatura, o protocolo de autorização, a situação na SEFAZ, a versão do leiaute, os dígitos verificadores da chave e do CPF/CNPJ, nem a coerência entre a chave e os campos. A chave pode legitimamente divergir do emitente: na NF-e avulsa, por exemplo, ela leva o CNPJ da SEFAZ.

O emitente é sempre o grupo `emit`, inclusive na NFS-e emitida pelo tomador ou pelo intermediário. O segundo participante é opcional nos três leiautes.

Participante estrangeiro fica sem CPF/CNPJ gravado. Isso cobre `idEstrangeiro` na NF-e, CNPJ só com zeros no CT-e e `NIF` ou `cNaoNIF` na NFS-e.

O valor do documento é o total bruto de cada leiaute: `vNF`, `vTPrest` e `vServ`. Os totais da reforma tributária (`vNFTot`, `vTotDFe`, `vTotNF`) ficam de fora por dois motivos: são opcionais, e a documentação oficial do CT-e se contradiz sobre a composição do `vTotDFe`.

Os XMLs de exemplo do repositório são fictícios e seguem estas regras: têm `mod`, chave com a composição certa e CPF/CNPJ com dígito verificador válido.

## Consequências

Uma NFC-e ou um CT-e OS recebe 422 com o motivo.

Um XML com a estrutura certa e assinatura falsa é aceito. O README diz isso.

Quando a NFS-e de produção passar a aceitar CNPJ alfanumérico, nada muda na API.

Fontes conferidas em 2026-11-30:
- NF-e: pacote PL_010h v1.03, MOC 7.0, NT 2026.004 e NT Conjunta 2025.001, no Portal da NF-e.
- CT-e: pacote 4.00 de 08/06/2026, MOC 4.00 e NT 2026.004, no Portal do CT-e.
- NFS-e: esquemas v1.01 de 09/02/2026, Anexo I SEFIN/ADN v1.01, esquemas de produção restrita de 24/11/2026 e NT 009, em gov.br/nfse.
