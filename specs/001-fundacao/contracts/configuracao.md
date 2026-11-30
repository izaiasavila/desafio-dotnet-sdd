# Contrato de configuração: Fundação

## Chaves

| Chave | Variável de ambiente | Desenvolvimento | Fora do desenvolvimento |
|---|---|---|---|
| `ConnectionStrings:FiscalDocuments` | `ConnectionStrings__FiscalDocuments` | `appsettings.Development.json`, com a credencial padrão do contêiner local | variável de ambiente |
| `Authentication:Schemes:Bearer:ValidIssuer` | `Authentication__Schemes__Bearer__ValidIssuer` | escrita pelo `dotnet user-jwts` | variável de ambiente |
| `Authentication:Schemes:Bearer:ValidAudiences:0` | `Authentication__Schemes__Bearer__ValidAudiences__0` | escrita pelo `dotnet user-jwts` | variável de ambiente |
| `Authentication:Schemes:Bearer:Authority` | `Authentication__Schemes__Bearer__Authority` | não usada | obrigatória |
| chave de assinatura do `user-jwts` | no `user-secrets` | `dotnet user-jwts` | não usada |

A senha e o usuário do `appsettings.Development.json` são os padrão do contêiner descartável (`docs/arquitetura.md`, seção Segurança). Em qualquer outro ambiente, a conexão vem da variável de ambiente.

## Mensagens de falha

A API termina antes de aceitar chamadas e escreve uma linha por item inválido, no formato:

```
Configuração inválida: <chave>: <regra>
```

Exemplos:

```
Configuração inválida: ConnectionStrings:FiscalDocuments: ausente
Configuração inválida: Authentication:Schemes:Bearer:ValidAudiences: pelo menos uma audiência
Configuração inválida: Authentication:Schemes:Bearer:Authority: obrigatória fora do ambiente de desenvolvimento
```

Nenhuma mensagem traz o valor da chave, nem parte dele.

## Variáveis só dos testes

| Variável | Uso |
|---|---|
| `FISCAL_TESTS_POSTGRES` | conexão de administração de um PostgreSQL local. Quando existe, os testes não sobem contêiner de banco e criam um banco próprio por classe |
| `FISCAL_TESTS_RABBITMQ` | URI AMQP de um RabbitMQ local, com um vhost só dos testes. Quando existe, os testes não sobem contêiner de broker |

Use servidores só dos testes: a suíte cria e remove bancos neles.
