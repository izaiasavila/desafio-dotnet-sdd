# Guia de validação: Qualidade e performance

Cada passo diz o que rodar e o que esperar. As saídas reais vão para `evidencias/`.

## Pré-requisitos

```bash
docker compose up -d --wait
```

## 1. Os ajustes de contrato

```bash
dotnet test --filter "FullyQualifiedName~UploadMediaType|FullyQualifiedName~UploadOpenApi|FullyQualifiedName~UnknownQueryParameter|FullyQualifiedName~SearchKeyRestart"
```

Esperado: tudo passa. Os mesmos testes falham antes da implementação (`evidencias/us*-vermelho.txt`).

Conferência manual, com a API no ar (README, passo 3) e o `TOKEN`:

```bash
curl -s -o /dev/null -w "%{http_code}\n" -H "Authorization: Bearer $TOKEN" -d "file=x" http://localhost:5080/api/documents                      # 415
curl -s -o /dev/null -w "%{http_code}\n" -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/documents?issuerUF=PE"              # 200 (a caixa não importa)
curl -s -H "Authorization: Bearer $TOKEN" "http://localhost:5080/api/documents?uf=PE"                                                     # 400 consulta.parametro_desconhecido
curl -s http://localhost:5080/openapi/v1.json | python3 -c 'import json,sys; d=json.load(sys.stdin); print(list(d["paths"]["/api/documents"]["post"]["requestBody"]["content"]))'   # ['multipart/form-data']
```

## 2. A carga

```bash
tests/load/rodar.sh
```

Esperado: código 0 em até 20 minutos, `evidencias/carga.txt` com os cinco cenários `aprovado`, a integridade conferida e `APROVADO` no fim. Para ver a falha, baixe um limite no `cenarios.js` (por exemplo o do detalhe para 1 ms): o comando sai com código 1 e diz qual cenário.

## 3. A matriz e a auditoria

```bash
dotnet run tools/rastreabilidade.cs -- --matriz
dotnet run tools/rastreabilidade.cs -- --executar-verificacoes
dotnet list package --vulnerable --include-transitive
dotnet test tests/FiscalDocuments.ArchitectureTests --filter "FullyQualifiedName~DependencyPolicy"
```

Esperado: a matriz lista todos os requisitos; a auditoria diz "N requisitos, N com evidência" sem aviso de matriz; nenhum pacote vulnerável; a política de licenças passa. Mude uma marcação `Requisito` de um teste sem rodar `--matriz` e a auditoria falha.

## 4. Compose e README

```bash
docker compose config | grep -E "host_ip|published"
```

Esperado: `host_ip: 127.0.0.1` nas três portas publicadas. Siga o README num clone novo, como na entrega.
