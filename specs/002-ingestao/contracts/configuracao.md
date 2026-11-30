# Contrato de configuração: Ingestão de documentos

Chaves novas, validadas na subida junto das da 001 (`specs/001-fundacao/contracts/configuracao.md`). A mensagem de falha é `Configuração inválida: <chave>: <regra>` e nunca mostra o valor.

| Chave | Variável de ambiente | Regra | Falha nomeia |
|---|---|---|---|
| `Encryption:Keys:<id>` | `Encryption__Keys__<id>` | pelo menos uma chave. Cada valor é Base64 de exatamente 32 bytes | `Encryption:Keys` |
| `Encryption:ActiveKeyId` | `Encryption__ActiveKeyId` | obrigatória, e existe em `Encryption:Keys` | `Encryption:ActiveKeyId` |
| `Encryption:IndexKey` | `Encryption__IndexKey` | obrigatória. Base64 de exatamente 32 bytes | `Encryption:IndexKey` |
| `RateLimiting:UploadsPerMinute` | `RateLimiting__UploadsPerMinute` | inteiro maior que zero. Padrão 100 em `appsettings.json` | `RateLimiting:UploadsPerMinute` |

Exemplos de mensagem:

```
Configuração inválida: Encryption:IndexKey: ausente
Configuração inválida: Encryption:Keys:k1: deve ser Base64 de 32 bytes
Configuração inválida: Encryption:ActiveKeyId: deve existir em Encryption:Keys
Configuração inválida: RateLimiting:UploadsPerMinute: deve ser maior que zero
```

## Desenvolvimento

As chaves vêm do `user-secrets`, nunca do repositório:

```bash
dotnet user-secrets set "Encryption:Keys:k1" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
dotnet user-secrets set "Encryption:ActiveKeyId" "k1" --project src/FiscalDocuments.Api
dotnet user-secrets set "Encryption:IndexKey" "$(openssl rand -base64 32)" --project src/FiscalDocuments.Api
```

Sem elas a API não sobe, e a mensagem diz qual falta. Perder as chaves torna ilegíveis os XMLs já gravados com elas: guarde um backup.

## Testes

Os testes geram as próprias chaves a cada execução e as injetam na fábrica da API. Nada vem do `user-secrets`.
