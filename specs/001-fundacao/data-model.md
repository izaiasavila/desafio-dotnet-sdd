# Modelo de dados: Fundação

Esta feature não grava dados de negócio. As entidades da spec são conceitos de execução: o que chega, o que se valida e o que se devolve. O modelo do domínio fiscal nasce na 002.

## Token de acesso (entrada)

Não é guardado. A API lê estas claims:

| Claim | Uso | Regra |
|---|---|---|
| `iss` | emissor | igual a `Authentication:Schemes:Bearer:ValidIssuer` |
| `aud` | audiência | uma das `ValidAudiences` |
| `exp` | validade | não expirado |
| `scope` | escopos | uma ou várias claims; cada uma pode ter vários escopos separados por espaço |
| `sub` | identidade de quem chama | usada em log nas features seguintes; não é regra da 001 |

A assinatura é validada com a chave do provedor (fora de desenvolvimento) ou com a chave do `user-jwts` (em desenvolvimento).

## Escopo

Lista fixa, na Api. O nome do escopo é também o nome da política.

| Escopo.nome | Escopo.constante |
|---|---|
| `documents:read` | leitura |
| `documents:write` | escrita |
| `documents:delete` | exclusão |
| `documents:xml` | download do XML |

Regra: o escopo exigido tem de estar no conjunto de escopos do token, por igualdade exata. `documents:readx` e `documents:` não valem.

## Resultado e erro (Application)

| Tipo | Campos | Regra |
|---|---|---|
| `Result` / `Result<T>` | `IsSuccess`, `Value`, `Error` | sucesso tem valor, falha tem erro, nunca os dois |
| `Error` | `Type`, `Code`, `Message`, `Fields` | `Fields` só para erro de campo, com o nome do campo e a mensagem |
| `ErrorType` | `Validation`, `NotFound`, `Gone`, `Conflict`, `PreconditionFailed`, `Unprocessable`, `PreconditionRequired`, `TooManyRequests` | cada valor corresponde a um status só |

| `ErrorType.valor` | `ErrorType.status` |
|---|---|
| `Validation` | 400 |
| `NotFound` | 404 |
| `Gone` | 410 |
| `Conflict` | 409 |
| `PreconditionFailed` | 412 |
| `Unprocessable` | 422 |
| `PreconditionRequired` | 428 |
| `TooManyRequests` | 429 |

O mapeamento fica num lugar só da Api. Um valor de `ErrorType` sem linha no mapeamento é erro de teste.

## Erro de resposta (ProblemDetails)

| Campo | Regra |
|---|---|
| `type` | URI do tipo, no padrão do framework |
| `title` | frase curta do status |
| `status` | o status HTTP |
| `detail` | só quando há motivo seguro de mostrar. No 500, ausente |
| `traceId` | sempre presente |
| `errors` | só no 400 de campos: nome do campo → lista de mensagens |
| `code` | só nos erros esperados dos casos de uso: o `Error.Code`, um identificador estável que quem integra pode testar. Ausente nos erros do framework e no 500 |

Nenhum campo traz token, senha, chave, valor de configuração ou pilha de execução.

## Configuração

| Chave | Obrigatória | Validação | Falha nomeia |
|---|---|---|---|
| `ConnectionStrings:FiscalDocuments` | sempre | texto aceito pelo construtor de string de conexão do Npgsql | a chave |
| `Authentication:Schemes:Bearer:ValidIssuer` | sempre | não vazio | a chave |
| `Authentication:Schemes:Bearer:ValidAudiences` | sempre | ao menos um item, nenhum vazio | a chave |
| `Authentication:Schemes:Bearer:Authority` | fora de desenvolvimento | URL absoluta `https` | a chave |

A mensagem de falha cita a chave e a regra. Nunca o valor. Detalhes em [contracts/configuracao.md](contracts/configuracao.md).

## Versão do esquema do banco

A tabela de histórico de migrations do EF Core é o único dado gravado.

| Versão do esquema do banco.migration | Versão do esquema do banco.efeito |
|---|---|
| `Fundacao` | nenhum objeto de negócio; só registra a versão inicial |

Regra: depois de a API subir, o histórico tem uma linha por migration, mesmo com dois processos subindo juntos.

## Entrada e saída do script de rastreabilidade

Descritas em [contracts/rastreabilidade.md](contracts/rastreabilidade.md).
