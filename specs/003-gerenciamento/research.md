# Pesquisa: Gerenciamento de documentos

Decisões da Phase 0. Cada uma diz o que foi escolhido, por quê e o que foi descartado. Nenhuma dúvida ficou aberta.

## R1. Pacotes

**Decisão**: nenhum pacote novo. A versão usa o suporte do provedor Npgsql ao `xmin`, o JSON usa `System.Text.Json`, e a resposta de arquivo usa `Results.File` do ASP.NET Core.

**Por quê**: a política de licenças e de versões (ADR 21) fica intacta, e `docs/dependencias.md` não muda.

## R2. Versão do documento

**Decisão**: a versão é a coluna de sistema `xmin` do PostgreSQL, mapeada como propriedade de concorrência do EF Core, sem coluna nova (ADR 14). O `ETag` é o valor entre aspas, forte: `"1234"`. O `If-Match` aceito é só esse valor exato.

**Por quê**: `xmin` muda a cada `UPDATE` da linha, inclusive a exclusão, e o EF Core já o usa para o `WHERE` do `UPDATE`, então a detecção de conflito é do banco.

**Descartado**: coluna `version` incrementada pela aplicação (mais código e uma segunda fonte de verdade); `If-Match: *` e valor fraco (a spec pede a versão lida no detalhe, e `*` pularia a verificação).

## R3. Paginação

**Decisão**: deslocamento (`page` a partir de 1 e `pageSize`), com ordem fixa por emissão decrescente e identificador decrescente, e uma segunda consulta para o total. Padrão 20, máximo 100, fora disso 400.

**Por quê**: a spec pede página, total de itens e total de páginas (FR-005). Com ordem total e índice na ordem, a primeira página custa pouco, e o total em 100 mil linhas cabe nos limites da 005.

**Descartado**: paginação por cursor (não dá total de páginas nem salto de página, que a spec pede); ordenação escolhida por quem consulta (fora do escopo).

## R4. Filtros e índices

**Decisão**: os filtros viram um `WHERE` único, combinado com "e". CPF e CNPJ do emitente e do segundo participante são normalizados como na gravação (`CpfCnpj.TryCreate`) e comparados pelo HMAC, cada um na sua coluna de hash. A chave exige o formato de 44 ou 50 posições e é comparada pelo hash. O período compara `issue_date`. Cinco índices: ordem da lista (parcial, sem excluídos), `issue_date`, `issuer_document_hash`, `recipient_document_hash` e `access_key_hash`.

**Por quê**: o índice único da 002 começa por `type`, então a busca por chave sem tipo precisa de um índice próprio. Tipo e UF têm pouca seletividade e dispensam índice nesta fatia; a 005 mede e decide.

**Descartado**: índice composto para cada combinação de filtros (explosão sem medição); `LIKE` ou busca parcial (o banco não tem o número).

## R5. Casos de uso e leitura

**Decisão**: uma consulta por caso de uso (`ListDocuments`, `GetDocument`, `GetDocumentXml`) lê direto com projeção `AsNoTracking`, numa porta `IDocumentQueries`. A alteração e a exclusão usam outra porta, `IDocumentCommands`. O que sai é um DTO com CPF e chave já na forma de exibição, vindos das colunas mascaradas da 002, então a API não consegue vazar o número.

**Por quê**: mantém o Domain sem EF e sem leitura em massa, e o mascaramento já está no banco.

**Descartado**: carregar a entidade `Document` para listar (peso sem ganho); um repositório único para leitura e escrita (mistura duas formas de uso).

## R6. Alteração do status

**Decisão**: o `PATCH` lê só `{"status": "Reviewed"}`. A transição é do Domain: `Received` → `Reviewed`, e qualquer outra, inclusive repetir o status, é 422. O corpo ilegível, com campo a mais ou com status desconhecido responde 400 com o código `documento.corpo_invalido`. A ordem das verificações é: escopo, corpo (400), `If-Match` ausente (428), documento inexistente (404), excluído (410), versão antiga (412), transição (422). A gravação carrega a versão lida no `WHERE`; se a linha mudou entre a leitura e a gravação, o EF devolve conflito e a resposta é 412.

**Por quê**: o 412 antes do 422 evita que um cliente com versão velha receba uma resposta de regra sobre um estado que já não é o dele.

**Descartado**: tratar `Reviewed` repetido como sucesso (a spec decidiu 422); aceitar `If-Match` fraco.

## R7. Exclusão

**Decisão**: o `DELETE` faz um `UPDATE` só de `deleted_at`, sem tocar no status. Excluído de novo é 204. Com `If-Match`, a condição vai no `WHERE`; sem linha atingida, uma leitura separa 404, 204 (já excluído) e 412. O `UPDATE` muda o `xmin`, então uma alteração que leu a versão anterior recebe 412 (ou 410, se a exclusão já era visível).

**Por quê**: um `UPDATE` de uma coluna não sobrescreve um status que outro pedido acabou de gravar, e o `xmin` novo é o que invalida o `PATCH` concorrente.

**Descartado**: carregar a entidade e salvar (reescreveria o status com o valor lido).

## R8. Download do XML

**Decisão**: o caso de uso lê a linha de conteúdo e o estado de exclusão, chama o protetor da 002 com o identificador do documento e devolve os bytes. A resposta é `application/xml` com o nome `<id>.xml`. Se a chave não está na configuração ou a etiqueta não confere, o caso de uso registra em log só o identificador do documento e o da chave, e deixa a exceção subir para o 500 sem detalhe.

**Por quê**: o protetor já faz a conferência, e a spec manda 500 sem detalhe interno nesse caso.

**Descartado**: 404 ou 503 para chave faltando (esconderiam um erro de operação).

## R9. Documento excluído no envio

**Decisão**: `ExistingDocument` ganha `IsDeleted` com padrão `false`. O caso de uso de envio, ao achar a chave de um documento excluído, responde 409 `documento.excluido` antes de comparar o conteúdo.

**Por quê**: cumpre a linha do ADR 6, e o padrão evita alterar os testes da 002.

## R10. Privacidade da consulta

**Decisão**: o CPF do filtro viaja na URL (decisão do clarify). A configuração `Microsoft.AspNetCore: Warning` já impede o log de início de requisição, que traz a query string. Um teste captura os logs de um fluxo com filtro por CPF e falha se o número aparecer. Os erros 400 citam o nome do parâmetro e a regra, nunca o valor.

**Por quê**: a spec aceita o risco de proxies e navegadores, mas não aceita que a própria API registre o número.

**Descartado**: mascarar a query string no log (mais código do que simplesmente não registrá-la).
