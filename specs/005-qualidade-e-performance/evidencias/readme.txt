# README seguido num clone novo desta branch (T055)    Data: 2026-11-30
# Sem os user-secrets da máquina (pasta pessoal vazia), com contêineres novos do Compose e a carga reduzida (--quantidade 2000).
# Uma primeira tentativa dentro de /private/tmp não conseguiu montar a pasta no contêiner do k6 (o Docker Desktop só compartilha pastas sob /Users) e uma anterior, com o Compose de desenvolvimento ligado, nem subiu os contêineres do clone por conflito de porta; as duas foram descartadas e a execução abaixo é a que valeu.

=== clone
017afef docs: registra a 005 no estudo de caso e atualiza a situação

=== token
token com 417 caracteres

=== chaves
Successfully saved Encryption:Keys:k1 to the secret store.
Successfully saved Encryption:ActiveKeyId to the secret store.
Successfully saved Encryption:IndexKey to the secret store.

=== docker compose up -d --wait
 Container readme-check-postgres-1 Waiting 
 Container readme-check-postgres-1 Healthy 
 Container readme-check-rabbitmq-1 Healthy 

=== API
HTTP/1.1 200 OK
HTTP/1.1 200 OK
fail no log da API: 1
fail: Microsoft.EntityFrameworkCore.Database.Command[20102]
      Failed executing DbCommand (4ms) [Parameters=[], CommandType='Text', CommandTimeout='30']
      SELECT "MigrationId", "ProductVersion"
openapi 200
scalar 302

=== enviar
HTTP/1.1 201 Created
{"id":"01a22d01-4532-74b2-a037-82b56db9f41a","type":"Nfe","accessKey":"26260511222333000181550010000001231123456780","created":true}
reenvio 200
{"id":"01a22d01-45d5-7858-832f-176789a4a847","type":"Cte","accessKey":"26260511222333000181570010000000101112233443","created":true} 201
{"id":"01a22d01-45e9-7217-88fb-617a0d6181be","type":"Nfse","accessKey":"26116062211222333000181000000000012326050000000017","created":true} 201

=== contrato (quickstart 1)
formulário url-encoded: 415
issuerUF=PE (caixa diferente): 200
{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1","title":"Bad Request","status":400,"detail":"A consulta traz um parâmetro que o contrato não tem.","code":"consulta.parametro_desconhecido","traceId":"00-cb3db3fea1e3ea82bc4b81d812eebcd6-030c48c51770ef7c-00"} 400
openapi do envio: ['multipart/form-data'] ['200', '201', '400', '401', '403', '409', '413', '415', '422', '429']

=== listar
{"items":[{"id":"01a22d01-4532-74b2-a037-82b56db9f41a","type":"Nfe","accessKey":"26260511222333000181550010000001231123456780","number":"123","series":"1","issuedAt":"2026-05-10T17:30:00+00:00","issueDate":"2026-05-10","issuerDocument":"11222333000181","issuerUf":"PE","recipientDocument":"***.654.321-**","totalAmount":1500.00,"status":"Received","receivedAt":"2026-11-30T15:09:47.698652+00:00"}],"page":1,"pageSize":20,"totalItems":1,"totalPages":1}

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

envio      p95 29.4 ms (limite 100 ms), erro 0.00%, 600 pedidos: aprovado
listagem   p95 10.7 ms (limite 200 ms), erro 0.00%, 94671 pedidos: aprovado
detalhe    p95 4.8 ms (limite 50 ms), erro 0.00%, 223775 pedidos: aprovado
resumo     p95 3.5 ms (limite 50 ms), erro 0.00%, 282426 pedidos: aprovado
download   p95 5.5 ms (limite 50 ms), erro 0.00%, 196650 pedidos: aprovado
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
envio           29.4          100   0.00%      600  aprovado
listagem        10.7          200   0.00%    94671  aprovado
detalhe          4.8           50   0.00%   223775  aprovado
resumo           3.5           50   0.00%   282426  aprovado
download         5.5           50   0.00%   196650  aprovado

envios aceitos (201): 600, soma: 15885.00

## Integridade
Integridade do resumo: 600 documentos e 15885.00 no resumo, iguais aos envios aceitos (0 s de espera)
eventos pendentes no outbox: 0
mensagens em carga.summary.error: 0
mensagens em carga.summary.rejected: 0

## Resultado
APROVADO

real	3m21.323s
user	5m14.838s
sys	3m1.395s

=== derrubar
 Network readme-check_default Removed 
