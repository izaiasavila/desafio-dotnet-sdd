# Dependências

Lista de pacotes, versões e licenças da solução. O teste `DependencyPolicyTests` compara esta lista com o `Directory.Packages.props` e com os pacotes restaurados, e recusa qualquer licença fora da lista aprovada (ADR 21).

Licenças aprovadas para pacotes: MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause e PostgreSQL. Uma expressão com `OR` passa quando uma das alternativas está na lista.

Atualizar um pacote é uma mudança explícita: mude a versão no `Directory.Packages.props` e a linha correspondente aqui.

## Pacotes declarados no `Directory.Packages.props`

| Pacote | Versão | Licença | Projeto |
|---|---|---|---|
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.15 | MIT | Api |
| Microsoft.AspNetCore.OpenApi | 10.0.15 | MIT | Api |
| Scalar.AspNetCore | 3.3.0 | MIT | Api |
| Microsoft.EntityFrameworkCore | 10.0.15 | MIT | Infrastructure |
| Microsoft.EntityFrameworkCore.Design | 10.0.15 | MIT | Infrastructure, só em tempo de design |
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | PostgreSQL | Infrastructure |
| MediatR | 12.5.0 | Apache-2.0 | Application |
| Microsoft.AspNetCore.Mvc.Testing | 10.0.15 | MIT | IntegrationTests |
| Microsoft.NET.Test.Sdk | 18.12.0 | MIT | todos os testes |
| NUnit | 4.6.1 | MIT | todos os testes |
| NUnit3TestAdapter | 6.3.1 | MIT | todos os testes |
| NUnit.Analyzers | 4.15.0 | MIT | todos os testes |
| FluentAssertions | 7.2.2 | Apache-2.0 | todos os testes |
| NSubstitute | 6.2.0 | BSD-3-Clause | UnitTests |
| Testcontainers | 4.17.0 | MIT | IntegrationTests |
| Testcontainers.PostgreSql | 4.17.0 | MIT | IntegrationTests |
| Testcontainers.RabbitMq | 4.17.0 | MIT | IntegrationTests |
| RabbitMQ.Client | 7.2.2 | Apache-2.0 OR MPL-2.0 | Infrastructure e IntegrationTests |
| NetArchTest.Rules | 1.3.2 | MIT | ArchitectureTests |

O `MediatR` 12.5.0 e o `FluentAssertions` 7.2.2 são as últimas versões com licença Apache-2.0. As versões seguintes passaram a licença comercial (ADR 5, ADR 21).

### Licença declarada fora do nuspec

O pacote `NetArchTest.Rules` 1.3.2 não traz expressão de licença no nuspec. O repositório do projeto declara a licença MIT, e é essa declaração que vale para o teste: **NetArchTest.Rules, MIT**. O pacote `Mono.Cecil` traz só uma `licenseUrl` apontando para a licença MIT, e vale a mesma regra.

## Famílias

Os pacotes das famílias abaixo vêm do runtime e do SDK, todos com a licença MIT no nuspec. O teste exige a licença aprovada de cada um, mas não exige uma linha por pacote.

| Pacote | Versão | Licença | Observação |
|---|---|---|---|
| Microsoft.* | 10.0.x | MIT | pacotes da plataforma .NET e do ASP.NET Core |
| System.* | 10.0.x | MIT | pacotes da biblioteca base |

## Transitivos fora das famílias

| Pacote | Versão | Licença | Trazido por |
|---|---|---|---|
| BouncyCastle.Cryptography | 2.7.0 | MIT | SSH.NET |
| Castle.Core | 5.1.1 | Apache-2.0 | NSubstitute |
| Docker.DotNet.Enhanced | 4.3.3 | MIT | Testcontainers |
| Docker.DotNet.Enhanced.Handler.Abstractions | 4.3.3 | MIT | Testcontainers |
| Docker.DotNet.Enhanced.LegacyHttp | 4.3.3 | MIT | Testcontainers |
| Docker.DotNet.Enhanced.NPipe | 4.3.3 | MIT | Testcontainers |
| Docker.DotNet.Enhanced.NativeHttp | 4.3.3 | MIT | Testcontainers |
| Docker.DotNet.Enhanced.Unix | 4.3.3 | MIT | Testcontainers |
| Docker.DotNet.Enhanced.X509 | 4.3.3 | MIT | Testcontainers |
| Humanizer.Core | 2.14.1 | MIT | Microsoft.EntityFrameworkCore.Design |
| MediatR.Contracts | 2.0.1 | Apache-2.0 | MediatR |
| Mono.Cecil | 0.11.3 | MIT | NetArchTest.Rules |
| Mono.TextTemplating | 3.0.0 | MIT | Microsoft.EntityFrameworkCore.Design |
| Newtonsoft.Json | 13.0.4 | MIT | Microsoft.EntityFrameworkCore.Design |
| Npgsql | 10.0.4 | PostgreSQL | Npgsql.EntityFrameworkCore.PostgreSQL |
| SSH.NET | 2026.0.0 | MIT | Testcontainers |
| SharpZipLib | 1.4.2 | MIT | Testcontainers |

## Ferramentas externas

Rodam como processo separado, não são distribuídas com o sistema e não passam pelo teste de licenças de pacotes.

| Ferramenta | Licença | Uso |
|---|---|---|
| PostgreSQL | PostgreSQL | banco de dados, em contêiner |
| RabbitMQ | MPL-2.0 | broker de mensagens, em contêiner |
| k6 | AGPL-3.0 | testes de carga, executado como ferramenta de linha de comando |

### Imagens de contêiner

As imagens abaixo têm tag fixa (ADR 21) e rodam como processos separados: não são ligadas ao código nem distribuídas com ele, e a lista de licenças aprovadas vale só para pacotes. A AGPL-3.0 do k6 não se estende ao projeto, porque o k6 só faz pedidos HTTP à API. A lista não é tabela de propósito: o teste de pacotes lê toda linha de tabela deste arquivo como um pacote.

- `postgres:17.12-alpine`: licença PostgreSQL. Banco de desenvolvimento (`docker-compose.yml`) e dos testes de integração.
- `rabbitmq:4.4.1-management-alpine`: licença MPL-2.0. Broker de desenvolvimento (`docker-compose.yml`) e dos testes de integração.
- `grafana/k6:1.4.2`: licença AGPL-3.0. Teste de carga (`tests/load/rodar.sh`), quando o `k6` não está instalado na máquina.
