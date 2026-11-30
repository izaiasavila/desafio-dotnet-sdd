# README, caminho com Docker, num clone novo (T018)    Data: 2026-11-30
# Compose de desenvolvimento parado, pasta pessoal vazia (sem os user-secrets da máquina), clone numa pasta sob /Users, até a carga reduzida (--quantidade 2000).

=== clone
f17443f docs: fecha o README, as melhorias e a leitura do estudo de caso e cobre a entrega com testes

=== token
token com 417 caracteres

=== chaves
Successfully saved Encryption:Keys:k1 to the secret store.
Successfully saved Encryption:ActiveKeyId to the secret store.
Successfully saved Encryption:IndexKey to the secret store.

=== docker compose up -d --wait
 Container readme-check-rabbitmq-1 Waiting 
 Container readme-check-postgres-1 Healthy 
 Container readme-check-rabbitmq-1 Healthy 

=== API
HTTP/1.1 200 OK
HTTP/1.1 200 OK
fail no log da API: 1
fail: Microsoft.EntityFrameworkCore.Database.Command[20102]
      Failed executing DbCommand (3ms) [Parameters=[], CommandType='Text', CommandTimeout='30']
      SELECT "MigrationId", "ProductVersion"
openapi 200
scalar 302

=== enviar
HTTP/1.1 201 Created
{"id":"01a22d27-f59b-7bb8-8c11-7149b0fea307","type":"Nfe","accessKey":"26260511222333000181550010000001231123456780","created":true}
reenvio 200
{"id":"01a22d27-f62d-7cdc-b109-22a5f2a15579","type":"Cte","accessKey":"26260511222333000181570010000000101112233443","created":true} 201
{"id":"01a22d27-f63b-7a37-b75a-ab9dfd9583e1","type":"Nfse","accessKey":"26116062211222333000181000000000012326050000000017","created":true} 201

=== contrato (quickstart 1)
formulário url-encoded: 415
issuerUF=PE (caixa diferente): 200
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"Bad Request","status":400,"detail":"A consulta traz um parâmetro que o contrato não tem.","code":"consulta.parametro_desconhecido","traceId":"00-cba748ab400effcbcaec0a260056c084-c9c562fc4de54d14-00"} 400
openapi do envio: ['multipart/form-data'] ['200', '201', '400', '401', '403', '409', '413', '415', '422', '429']

=== listar
{"items":[{"id":"01a22d27-f59b-7bb8-8c11-7149b0fea307","type":"Nfe","accessKey":"26260511222333000181550010000001231123456780","number":"123","series":"1","issuedAt":"2026-05-10T17:30:00+00:00","issueDate":"2026-05-10","issuerDocument":"11222333000181","issuerUf":"PE","recipientDocument":"***.654.321-**","totalAmount":1500.00,"status":"Received","receivedAt":"2026-11-30T15:52:03.227435+00:00"}],"page":1,"pageSize":20,"totalItems":1,"totalPages":1}

=== detalhe
HTTP/1.1 200 OK
ETag: "745"

=== xml
XML idêntico

=== patch
200

=== worker
Healthy 200
Healthy 200

=== resumo
{"date":"2026-05-10","totalCount":2,"totalAmount":1820.50,"items":[{"type":"Cte","issuerUf":"PE","documentCount":1,"totalAmount":320.50},{"type":"Nfe","issuerUf":"PE","documentCount":1,"totalAmount":1500.00}]}
{"date":"2026-05-11","totalCount":1,"totalAmount":800.00,"items":[{"type":"Nfse","issuerUf":"PE","documentCount":1,"totalAmount":800.00}]}

=== delete
204
detalhe depois 410
reenvio depois 409

=== reprocess
      Reprocessamento: 0 mensagens devolvidas da fila de erro.
Mensagens devolvidas da fila de erro: 0

=== árvore do clone depois de tudo

=== carga reduzida (README, passo 7)
Documentos semeados: 2000 em 1.7 s

envio      p95 20.3 ms (limite 100 ms), erro 0.00%, 600 pedidos: aprovado
listagem   p95 13.6 ms (limite 200 ms), erro 0.00%, 81890 pedidos: aprovado
detalhe    p95 4.7 ms (limite 50 ms), erro 0.00%, 220154 pedidos: aprovado
resumo     p95 4.0 ms (limite 50 ms), erro 0.00%, 253335 pedidos: aprovado
download   p95 5.3 ms (limite 50 ms), erro 0.00%, 202402 pedidos: aprovado
# Carga da 005    Data: 2026-11-30

## Máquina
sistema       Darwin 25.5.0 (arm64)
processador   Apple M4, 10 núcleos
memória       16 GB
.NET          10.0.404
Docker        29.5.2
k6            grafana/k6:1.4.2

## Massa inicial
Documentos semeados: 2000 em 1.7 s

## Cenários (20 usuários virtuais por 30 s, 2 APIs e 2 Workers)
cenário     p95 (ms)  limite (ms)    erro  pedidos  resultado
envio           20.3          100   0.00%      600  aprovado
listagem        13.6          200   0.00%    81890  aprovado
detalhe          4.7           50   0.00%   220154  aprovado
resumo           4.0           50   0.00%   253335  aprovado
download         5.3           50   0.00%   202402  aprovado

envios aceitos (201): 600, soma: 15824.40

## Integridade
Integridade do resumo: 600 documentos e 15824.40 no resumo, iguais aos envios aceitos (0 s de espera)
eventos pendentes no outbox: 0
mensagens em carga.summary.error: 0
mensagens em carga.summary.rejected: 0

## Resultado
APROVADO

real	3m22.201s
user	5m10.004s
sys	2m46.017s

=== derrubar
 Network readme-check_default Removed 

## Tempo até o primeiro documento (T043)
Repetido o caminho com Docker num clone novo, sem a carga, com o Compose de desenvolvimento parado:
tempo do clone até a API no ar: 18 s
tempo do clone até o primeiro documento enviado: 18 s
O tempo conta o clone, o token, as chaves, os contêineres do Compose já com as imagens baixadas, a compilação e a subida da API, com os pacotes NuGet já no cache da máquina. Sem o cache de pacotes e das imagens, o tempo cresce com o download; está dentro dos 15 minutos do SC-001 com folga.
