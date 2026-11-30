# 15. Guardar a data local da emissão

Data: 2026-11-30

## Status

Aceito

## Contexto

O XML traz a emissão com o fuso do emitente, por exemplo `2026-05-10T22:30:00-03:00`. Em UTC, esse documento cai no dia 11. Se a listagem filtrar pelo dia em UTC e o resumo somar pelo dia local, os dois discordam para o mesmo documento.

## Decisão

Gravar os dois valores:

- o instante da emissão, em UTC, para ordenar;
- a data local, como veio no XML, sem conversão.

O filtro de data da listagem, o evento e o resumo usam a data local. Na NFS-e, a emissão é a da nota (`infNFSe/dhProc`), não a da DPS (`docs/arquitetura.md`, seção "Regras fiscais").

## Consequências

Um documento aparece no mesmo dia na listagem e no resumo.

`issueDateFrom` e `issueDateTo` são datas, sem hora nem fuso, e a API não precisa saber o fuso de quem consulta.
