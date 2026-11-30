# 21. Fixar versões e aprovar licenças

Data: 2026-11-30

## Status

Aceito

## Contexto

Um build precisa dar o mesmo resultado em qualquer máquina. Um pacote com vulnerabilidade conhecida ou com licença comercial não pode entrar sem alguém perceber, como o MediatR a partir da 13 e o FluentAssertions a partir da 8.

## Decisão

- SDK fixado no `global.json`.
- Versões dos pacotes no `Directory.Packages.props`, com pinagem transitiva (`CentralPackageTransitivePinningEnabled`).
- `Directory.Build.props` com `TreatWarningsAsErrors`, `Nullable` e `NuGetAudit` em modo `all`.
- Imagens do Docker com tag fixa.
- Licenças aceitas para pacotes: MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause e PostgreSQL License. A lista de pacotes e licenças fica em `docs/dependencias.md`, criado na 001, e um teste compara os pacotes da solução com ela. A licença vem do nuspec do pacote. Uma expressão com `OR` vale se uma das alternativas é aprovada (o `RabbitMQ.Client` é `Apache-2.0 OR MPL-2.0`). Quando o nuspec não traz expressão (o `NetArchTest.Rules` é MIT no repositório dele), vale a licença declarada em `docs/dependencias.md`.
- Ferramentas que rodam como processo separado e não são distribuídas (PostgreSQL, RabbitMQ sob MPL-2.0, k6 sob AGPL-3.0) ficam listadas à parte no mesmo arquivo.
- O `NuGetAudit` com `TreatWarningsAsErrors` transforma os avisos NU1901 a NU1904 em erro no restore. A auditoria também roda como `dotnet list package --vulnerable --include-transitive`, e quem desenvolve confere que nenhum pacote vem listado, porque o comando sozinho sai com código 0. A saída vai no PR.

## Consequências

Atualizar um pacote é uma mudança explícita, com a linha em `docs/dependencias.md`.

Um pacote novo com licença fora da lista quebra o teste até alguém decidir.
