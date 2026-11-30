# Pesquisa: Ingestão de documentos

Decisões da Phase 0. Cada uma diz o que foi escolhido, por quê e o que foi descartado. Nenhuma dúvida ficou aberta. Os fatos de ambiente foram conferidos em 2026-11-30 num programa de teste: `AesGcm` com tamanho de tag explícito compila sem aviso, `Guid.CreateVersion7()` existe no .NET 10, e `Microsoft.AspNetCore.RateLimiting` e `System.Threading.RateLimiting` vêm no framework instalado (10.0.15).

## R1. Pacotes

**Decisão**: nenhum pacote novo. Cifra e HMAC usam `System.Security.Cryptography`, a leitura de XML usa `System.Xml.Linq`, o limite de envios usa o `RateLimiter` do ASP.NET Core, e os identificadores usam `Guid.CreateVersion7()`.

**Por quê**: a política de licenças e de versões (ADR 21) fica intacta, e `docs/dependencias.md` não muda. A pergunta que resta, nomes de coluna em `snake_case`, se resolve sem pacote (R5).

**Descartado**: `EFCore.NamingConventions` (um pacote só para nomear colunas, e cada coluna é mapeada de qualquer forma); `FluentValidation` e bibliotecas de XML (o leitor tem poucos caminhos fixos).

## R2. Leitura e validação do XML

**Decisão**: o leitor fica na Infrastructure, atrás de uma porta da Application. Carrega o XML com `XmlReaderSettings` de `DtdProcessing.Prohibit`, `XmlResolver = null` e limite de caracteres do documento. Descobre o tipo pelo nome local e pelo namespace da raiz (`nfeProc`, `cteProc`, `NFSe`). Lê os campos pelos caminhos de `docs/arquitetura.md`, seção "Regras fiscais", e devolve ou um documento lido ou o primeiro problema encontrado.

Validações, nesta ordem, parando no primeiro problema:
1. XML bem formado, sem DTD;
2. raiz e namespace conhecidos; raiz de evento ou de CT-e OS é raiz desconhecida;
3. modelo (`mod`) 55 na NF-e e 57 no CT-e;
4. cada campo extraído presente e no formato: chave, série, número, emissão, emitente, UF, valor, e os opcionais quando existem.

Os códigos de erro estão em `contracts/http.md`. O motivo cita o caminho do campo, nunca o valor.

**Formatos**: a data de emissão exige `AAAA-MM-DDThh:mm:ss` com fuso `±hh:00`, lida com `DateTimeOffset.ParseExact`. O valor segue as expressões da seção "Formatos comuns" e vira `decimal` com cultura invariante. O CNPJ aceita `[A-Z0-9]{12}[0-9]{2}`, o CPF `[0-9]{11}`, e a UF uma das 27 siglas, com `EX` só nos participantes.

**Por quê**: um único passe com `XDocument` e nomes qualificados é simples e o limite de 1 MiB mantém o custo baixo. Parar no primeiro problema dá uma resposta curta e estável, que o cliente corrige e reenvia.

**Descartado**: validar contra o XSD (fora do escopo, ADR 19); listar todos os problemas de uma vez (mais código e testes, sem pedido da spec).

## R3. Cifra do XML

**Decisão**: AES-256-GCM, `new AesGcm(chave, 16)`, nonce aleatório de 12 bytes por gravação, e os 16 bytes do identificador do documento como dado associado. A estrutura guardada leva o `KeyId`, o nonce, o texto cifrado e a tag. As chaves vêm de `Encryption:Keys:<id>` (32 bytes em Base64), a ativa de `Encryption:ActiveKeyId`. A decifra existe na porta desde já, usada pelos testes de ida e volta e pelo download da 003.

**Por quê**: é o ADR 7. O identificador como dado associado impede copiar um conteúdo para outro documento, e o `KeyId` permite trocar a chave ativa sem recifrar tudo.

**Descartado**: guardar o nonce junto do texto cifrado num só campo (esconde a estrutura sem ganho); cifrar por campo (o XML precisa ficar inteiro).

## R4. Valor de busca do CPF e da chave

**Decisão**: HMAC-SHA256 com a chave `Encryption:IndexKey` (32 bytes em Base64), sobre o valor normalizado precedido de um rótulo de contexto: `cpfcnpj:` para os documentos de participante e `chave:` para a chave de acesso. O resultado de 32 bytes é guardado, e o filtro e a unicidade usam a igualdade dele.

**Por quê**: o rótulo evita que um CPF e uma chave com o mesmo texto colidam. A chave de busca é separada da de cifra (ADR 8), então vazar uma não entrega a outra.

**Descartado**: SHA-256 sem chave (um CPF tem só 10^9 valores, e o hash se reverte por força bruta); um segundo texto cifrado por coluna (mais colunas, mais chave, sem busca).

## R5. Persistência

**Decisão**: três tabelas, nomes em `snake_case` mapeados explicitamente nas configurações do EF (sem pacote de convenção):
- `documents`: dados do documento em claro, valores de busca, chave de exibição, SHA-256 do arquivo e a data de recebimento;
- `document_contents`: o conteúdo cifrado, com chave primária igual ao id do documento;
- `outbox_messages`: o evento, com `payload` em `jsonb`, `created_at` e `sent_at` (nulo enquanto pendente).

O índice único é sobre `(type, access_key_hash)`, e o identificador é um UUID v7 gerado pela aplicação. A migration se chama `Ingestao`. Documento, conteúdo e evento são adicionados ao mesmo contexto e gravados num só `SaveChanges`, na mesma transação.

Fora desta migration, de propósito: `updated_at`, `deleted_at` e a versão `xmin` (nascem com a alteração e a exclusão, na 003), e o índice parcial dos eventos pendentes (nasce com o publicador, na 004). A tabela do evento já tem `sent_at`, porque "pendente" é o que o evento é.

**Por quê**: o princípio V (nada que a spec não peça) manda criar só o que a feature usa. As colunas de exclusão e versão não têm nenhum comportamento na 002.

**Descartado**: criar todas as colunas do desenho final agora (a spec não as pede); `jsonb` sem payload (o evento é o contrato fixo do ADR 10).

## R6. Idempotência e concorrência

**Decisão**: o caso de uso procura `(type, access_key_hash)` antes de gravar. Achando, compara o SHA-256: igual dá 200 com o id existente, diferente dá 409. Não achando, grava. Se o índice único recusar (código `23505` do PostgreSQL sobre esse índice), outro envio ganhou a disputa: o caso de uso descarta o que montou, procura de novo e segue a mesma regra. Qualquer outra falha de banco sobe como erro inesperado (500 sem detalhe).

**Por quê**: é o ADR 6, e o teste de concorrência (10 envios simultâneos, 20 repetições) prova que fica um documento e um evento.

**Descartado**: lock pessimista ou `INSERT ... ON CONFLICT DO NOTHING` sem releitura (esconde se o conteúdo bate); advisory lock por chave (mais peça do que o índice único já dá).

## R7. Endpoint e leitura do multipart

**Decisão**: o endpoint lê o pedido por `HttpRequest`, e não por parâmetro `IFormFile`, para devolver os erros do contrato: sem `multipart/form-data` responde 415, sem o campo `file`, com o campo vazio ou com mais de um responde 400, e arquivo acima de 1 MiB responde 413. O tipo de conteúdo declarado da parte `file` não é conferido (clarificação). O antiforgery é desligado nesse endpoint, porque a autenticação é por token. O limite do corpo do pedido é de 1 MiB mais 64 KiB de folga para o envelope, e o limite do arquivo é conferido pela aplicação.

Quando o corpo passa do limite do servidor, o ASP.NET Core lança `BadHttpRequestException` com o status 413. O tratador global de exceções da 001 passa a convertê-la para ProblemDetails com o status dela, sem detalhe interno, em vez de responder 500.

**Por quê**: ler por `HttpRequest` dá controle do status de cada caso e evita que o framework responda um 415 ou 400 sem corpo e fora do contrato.

**Descartado**: `IFormFile` no parâmetro do endpoint (os erros viriam do binding, sem os códigos do contrato); ler o corpo como `Stream` e montar o multipart à mão (mais código, mesma garantia).

## R8. Limite de envios

**Decisão**: o limitador de taxa do ASP.NET Core, em janela fixa de um minuto, particionado pela claim `sub`, com o limite de `RateLimiting:UploadsPerMinute` (padrão 100) e fila zero. A janela é uma opção interna (`UploadRateLimitOptions.Window`, padrão de um minuto) que só os testes alteram, por `PostConfigure`, para provar que o cliente volta a ser atendido na janela seguinte sem esperar um minuto. Não é configuração de produção. Fica depois da autenticação e da autorização no pipeline, e só no endpoint de envio, de modo que 401 e 403 não contam (clarificação). A rejeição escreve ProblemDetails 429 pelo mesmo mapeamento de erros e acrescenta `Retry-After` com os segundos até o fim da janela.

**Por quê**: é o ADR 17, sem pacote. A janela fixa deixa passar até o dobro do limite na virada do minuto, o que o ADR já aceita.

**Descartado**: janela deslizante e balde de tokens (comportamento mais suave que ninguém pediu); contador no banco (carrega o banco, que o limite existe para proteger).

## R9. Novos tipos de erro

**Decisão**: o `ErrorType` ganha `PayloadTooLarge` (413) e `UnsupportedMediaType` (415), com as linhas correspondentes no mapeamento da Api. O ADR 5, ratificado na 001, ganha as duas linhas na tabela. O 422 do XML usa `Unprocessable` com um código por categoria e o caminho do campo na mensagem.

**Por quê**: a 001 deixou o 413 e o 415 para esta feature, quando existe quem os gera.

## R10. Configuração

**Decisão**: `Encryption:Keys:<id>`, `Encryption:ActiveKeyId`, `Encryption:IndexKey` e `RateLimiting:UploadsPerMinute`, lidas por classes de opções com validador, no mesmo padrão da 001 (mensagem `Configuração inválida: <chave>: <regra>`, nunca o valor). A validação roda no começo da subida, junto da do banco e do token. Em desenvolvimento, as chaves vêm do `user-secrets` (o README traz os comandos com `openssl rand -base64 32`). Os testes geram as suas por execução e as injetam na fábrica da API.

**Regras**: cada chave de cifra e a de busca têm exatamente 32 bytes em Base64; a lista de chaves tem pelo menos uma; a chave ativa existe na lista; o limite é um inteiro maior que zero.

**Por quê**: ADR 18 e ADR 7. Um padrão só para toda configuração.

## R11. XMLs de exemplo

**Decisão**: três arquivos em `docs/exemplos`: `nfe.xml`, `cte.xml` e `nfse.xml`, escritos a partir da seção "Regras fiscais", só com os campos que o sistema lê mais os obrigatórios dos grupos presentes. Cada chave de acesso tem a composição correta e o dígito verificador calculado (módulo 11, pesos de 2 a 9 da direita para a esquerda, resto 0 ou 1 dá 0), e os CPF e CNPJ têm dígito válido. A NF-e e o CT-e usam CNPJ de empresa, e a NFS-e traz um tomador pessoa física. A NFS-e tem `dhProc` em dia diferente do `dhEmi` da DPS. Os casos de emitente pessoa física, para provar o mascaramento da chave, os testes montam em memória a partir dos exemplos, sem arquivo a mais.

Um teste calcula o dígito verificador de cada chave e o de cada CPF e CNPJ e confere contra o arquivo, para o exemplo não apodrecer.

**Por quê**: a spec pede os exemplos como parte da entrega, e eles são também a base dos testes de ida e volta.

## R12. Falha injetada na gravação

**Decisão**: o teste de atomicidade cria, no banco do próprio teste, uma restrição `CHECK` que sempre falha na tabela do evento (`ALTER TABLE outbox_messages ADD CONSTRAINT falha CHECK (false) NOT VALID`). O envio então falha na gravação do evento, e o teste confere que não ficaram nem documento nem conteúdo.

**Por quê**: injeta a falha no banco real, no mesmo passo do `SaveChanges`, sem alterar o código de produção.

**Descartado**: um dublê do repositório (não provaria a transação do banco).

## R13. Testes

**Decisão**: testes de unidade para os objetos de valor, o leitor com o catálogo de arquivos inválidos (pelo menos 20 casos, SC-003), a cifra, o HMAC e o caso de uso com portas falsas. Testes de integração para o endpoint inteiro: os três tipos, reenvio, conflito, concorrência (10 envios simultâneos, 20 repetições), erros, limite, configuração, varredura de CPF no banco e nos logs, atomicidade e os exemplos. Os testes de camada da 001 já cobrem o Domain sem pacote externo.

**Por quê**: cada FR tem teste com o identificador `002/FR-xxx` (constitution, princípio II).
