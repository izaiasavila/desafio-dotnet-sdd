# Contrato do comando da carga

## Comando

```bash
tests/load/rodar.sh [--quantidade N] [--sem-massa]
```

Roda na raiz do repositório. O PostgreSQL e o RabbitMQ do Compose precisam estar no ar (`docker compose up -d --wait`).

| Opção | Efeito | Padrão |
|---|---|---|
| `--quantidade N` | tamanho da massa inicial | 100000 |
| `--sem-massa` | só confere o ambiente e para, para quem quer ver as pré-condições sem esperar a massa | desligado |

## Pré-condições

`docker`, `dotnet` e `python3` no PATH; `k6` no PATH ou a imagem `grafana/k6:1.4.2` disponível ao Docker; as portas 5081, 5082, 5091 e 5092 livres. Qualquer falta termina o comando com código 2 e uma mensagem que diz o que faltou.

## Etapas

1. gera a chave de assinatura dos tokens, as chaves de cifra e de busca, em variáveis de ambiente do próprio comando, e coleta a descrição da máquina;
2. recria o banco `fiscal_documents_carga` e o vhost `carga` do RabbitMQ;
3. compila em Release e roda o `LoadSeed` (migrations, massa inicial e eventos marcados como enviados);
4. sobe 2 APIs (5081, 5082) e 2 Workers (saúde em 5091 e 5092) e espera todos ficarem prontos (`/health/ready`);
5. roda `cenarios.js` (envio, listagem, detalhe, resumo e download, nessa ordem);
6. roda a integridade: `integridade.js`, o outbox sem pendentes e as filas de erro e de rejeitadas vazias;
7. grava a evidência, varre a evidência contra vazamento, derruba os quatro processos e apaga o banco, o vhost e a pasta temporária. Tudo isso acontece também quando uma etapa falha.

## Ambiente do ambiente de carga

| Variável | Valor |
|---|---|
| banco | `Host=localhost;Database=fiscal_documents_carga;Username=postgres;Password=postgres` |
| RabbitMQ | `amqp://guest:guest@localhost:5672/carga` |
| prefixo das filas | `carga` |
| limite de envios | o padrão da API (100 por minuto por cliente), sem alteração |
| ambiente ASP.NET | `Development`, binários em Release (R5) |

## Saídas

| Saída | Onde |
|---|---|
| evidência | `specs/005-qualidade-e-performance/evidencias/carga.txt` |
| resumo do k6 | só na tela, nunca em arquivo versionado |

Formato de `carga.txt`:

```text
# Carga da 005    Data: AAAA-MM-DD
## Máquina
sistema, arquitetura, processador, núcleos, memória, .NET, Docker, k6
## Massa inicial
documentos, duração
## Cenários
cenário     p95 (ms)   limite (ms)   erro    resultado
envio       ...        100           0,00%   aprovado
...
## Integridade
envios aceitos, documentos no resumo, valor esperado, valor no resumo
eventos pendentes, mensagens em erro, mensagens rejeitadas
## Resultado
APROVADO ou REPROVADO
```

## Códigos de saída

| Código | Quando |
|---|---|
| 0 | os cinco cenários dentro dos limites e a integridade conferida |
| 1 | um p95 ou uma taxa de erro acima do limite (`thresholds` do k6, código 99); a mensagem diz cenário e limite |
| 3 | a integridade não bate; a mensagem mostra os valores esperados e os encontrados |
| 2 | pré-condição faltando ou falha de preparação |
| 4 | a evidência traria dado que não pode aparecer (token, nome de usuário, nome da máquina) |

Se um limite e a integridade falham na mesma execução, o código é 3. A evidência é gravada nos dois casos, com o resultado `REPROVADO`.

## Variáveis só para os controles negativos

`LIMITE_ENVIO`, `LIMITE_LISTAGEM`, `LIMITE_DETALHE`, `LIMITE_RESUMO` e `LIMITE_DOWNLOAD` baixam o limite do p95 de um cenário; `ESPERADO_EXTRA` soma documentos à contagem esperada da integridade; `EVIDENCIA` troca o arquivo da evidência; `DEPURAR=1` imprime cada resposta fora do esperado. Nenhuma altera arquivo versionado.

## Marcação de requisito

`cenarios.js` e `integridade.js` carregam, cada um, os comentários `Requisito: 005/FR-xxx` dos requisitos que medem, com o limite que faz o script falhar (constitution, princípio II).
