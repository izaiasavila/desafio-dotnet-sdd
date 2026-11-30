# Contrato de configuração: Processamento assíncrono dos documentos

Chaves do Worker, validadas na subida junto das da 001 e da 002 que ele usa. A mensagem de falha é `Configuração inválida: <chave>: <regra>` e nunca mostra o valor. O Worker não usa as chaves de cifra nem de busca. A falta do RabbitMQ na subida não é configuração inválida: o Worker continua tentando conectar.

| Chave | Variável de ambiente | Regra | Padrão |
|---|---|---|---|
| `ConnectionStrings:FiscalDocuments` | `ConnectionStrings__FiscalDocuments` | a mesma da 001 | |
| `ConnectionStrings:RabbitMq` | `ConnectionStrings__RabbitMq` | URI `amqp://` ou `amqps://` | `appsettings.Development.json`, com a credencial padrão da imagem local |
| `Messaging:Prefix` | `Messaging__Prefix` | de 1 a 40 letras minúsculas, dígitos, pontos e hifens | `documents` |
| `Messaging:DeliveryLimit` | `Messaging__DeliveryLimit` | inteiro de 2 a 1000. Entregas da fila do resumo antes de a mensagem ir para a fila de erro | `20` |
| `Worker:Health:Port` | `Worker__Health__Port` | inteiro de 1 a 65535 | `5090` |
| `Worker:Outbox:BatchSize` | `Worker__Outbox__BatchSize` | inteiro de 1 a 1000 | `100` |
| `Worker:Outbox:PollIntervalMilliseconds` | `Worker__Outbox__PollIntervalMilliseconds` | inteiro de 100 a 600000 | `2000` |
| `Worker:Outbox:RetentionDays` | `Worker__Outbox__RetentionDays` | inteiro de 1 a 3650 | `7` |
| `Worker:Consumer:Prefetch` | `Worker__Consumer__Prefetch` | inteiro de 1 a 1000 | `10` |
| `Worker:Consumer:RetryDelaysMilliseconds` | `Worker__Consumer__RetryDelaysMilliseconds` | lista de 1 a 10 inteiros crescentes de 100 a 86400000 | `10000,60000,300000` |

Exemplos de mensagem:

```
Configuração inválida: ConnectionStrings:RabbitMq: deve ser uma URI amqp ou amqps
Configuração inválida: Worker:Consumer:RetryDelaysMilliseconds: deve ser uma lista crescente de 1 a 10 valores
Configuração inválida: Messaging:Prefix: deve ter de 1 a 40 letras minúsculas, dígitos, pontos ou hifens
```

## Desenvolvimento

O `appsettings.Development.json` do Worker traz a conexão com o RabbitMQ do `docker-compose.yml` (credencial padrão da imagem, que vale só para o contêiner descartável) e a do PostgreSQL. Nenhuma chave de cifra é necessária.

```bash
docker compose up -d --wait
dotnet run --project src/FiscalDocuments.Worker
dotnet run --project src/FiscalDocuments.Worker -- reprocess-errors
```

## Testes

Cada classe de teste cria o seu banco e usa um `Messaging:Prefix` único, com esperas de centenas de milissegundos e lote pequeno. Nada vem do `user-secrets`.
