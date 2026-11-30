# README, caminho sem Docker, num clone novo (T017)    Data: 2026-11-30
# PostgreSQL 17.12 e RabbitMQ 4.4.1 nativos (Homebrew, instalados com a autorização da pessoa e removidos no fim), nenhum contêiner em execução, pasta pessoal vazia (sem os user-secrets da máquina), clone numa pasta sob /Users.
# O banco foi criado com createdb, como o README manda; o usuário e a senha do PostgreSQL são os padrão da configuração de desenvolvimento (postgres e postgres).

=== serviços nativos (versões)
postgres (PostgreSQL) 17.12 (Homebrew)
4.4.1
contêineres em execução: 0

=== PostgreSQL nativo: usuário postgres, senha postgres, porta 5432
initdb ok
postgres no ar

=== RabbitMQ nativo

=== clone
f17443f docs: fecha o README, as melhorias e a leitura do estudo de caso e cobre a entrega com testes

=== token
token com 417 caracteres

=== chaves
Successfully saved Encryption:Keys:k1 to the secret store.
Successfully saved Encryption:ActiveKeyId to the secret store.
Successfully saved Encryption:IndexKey to the secret store.

=== createdb (README, passo 1, sem Docker)
banco criado

=== API (a configuração de desenvolvimento já aponta para localhost:5432, postgres/postgres)
HTTP/1.1 200 OK
HTTP/1.1 200 OK

=== enviar e consultar
{"id":"01a22d25-ad48-72a0-8ef5-401310f1bdfb","type":"Nfe","accessKey":"26260511222333000181550010000001231123456780","created":true} 201
{"id":"01a22d25-ada3-7751-8ecd-3080b989103a","type":"Cte","a
reenvio 200
lista: 1 documento(s)

=== Worker (a configuração de desenvolvimento aponta para amqp://guest:guest@localhost:5672/)
Healthy 200
Healthy 200

=== resumo
{"date":"2026-05-10","totalCount":2,"totalAmount":1820.50,"items":[{"type":"Cte","issuerUf":"PE","documentCount":1,"totalAmount":320.50},{"type":"Nfe","issuerUf":"PE","documentCount":1,"totalAmount":1500.00}]}

=== dotnet test sem Docker (README, passo 6)
vhost fiscal-tests pronto
Aprovado!  – Com falha:     0, Aprovado:    38, Ignorado:     0, Total:    38, Duração: 746 ms - FiscalDocuments.ArchitectureTests.dll (net10.0)
Aprovado!  – Com falha:     0, Aprovado:   417, Ignorado:     0, Total:   417, Duração: 9 s - FiscalDocuments.UnitTests.dll (net10.0)
Aprovado!  – Com falha:     0, Aprovado:   255, Ignorado:     2, Total:   257, Duração: 1 m 42 s - FiscalDocuments.IntegrationTests.dll (net10.0)

=== parar os serviços
postgres parado
rabbitmq parado
(tempo total do roteiro: 2 min 9 s)

## Remoção dos pacotes instalados para esta verificação
Uninstalling /opt/homebrew/Cellar/postgresql@17/17.12...
Uninstalling /opt/homebrew/Cellar/rabbitmq/4.4.1...
Uninstalling /opt/homebrew/Cellar/erlang/29.1.3...
Uninstalling /opt/homebrew/Cellar/wxwidgets@3.2/3.2.12...
Uninstalling /opt/homebrew/Cellar/unixodbc/2.3.14...
pacotes removidos
