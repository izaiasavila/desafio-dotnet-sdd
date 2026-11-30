# Contrato HTTP: Ingestão de documentos

Um endpoint novo. Os erros seguem o formato único da 001 (`specs/001-fundacao/contracts/http.md`), com o campo `code` para quem integra testar.

## `POST /api/documents`

Escopo: `documents:write`. Corpo: `multipart/form-data` com uma parte `file`, o XML. O tipo de conteúdo declarado da parte não é conferido.

Limite do arquivo: 1 MiB (1.048.576 bytes). Um arquivo de exatamente 1 MiB é aceito se o conteúdo for válido.

### Sucesso

| Situação | Status | `created` |
|---|---|---|
| documento novo | 201, com `Location: /api/documents/{id}` | `true` |
| mesmo arquivo de um documento já gravado | 200, sem `Location` novo, com o mesmo `id` | `false` |

```json
{
  "id": "0193c5a2-7b1e-7c3a-9d4f-5e6a7b8c9d0e",
  "type": "Nfe",
  "accessKey": "26260511222333000181550010000001231123456789",
  "created": true
}
```

`type` é `Nfe`, `Cte` ou `Nfse`. A `accessKey` vai mascarada com `*` nas posições do documento do emitente quando a chave contém CPF, e em claro quando contém CNPJ.

A rota do `Location` nasce na 003. Nesta feature ela responde 404, e os testes conferem só o valor do cabeçalho.

### Erros

| Situação | Status | `code` |
|---|---|---|
| sem token | 401 | |
| sem o escopo de escrita | 403 | |
| multipart sem o campo `file` | 400 | `envio.arquivo_ausente` |
| campo `file` vazio | 400 | `envio.arquivo_vazio` |
| mais de um campo `file` | 400 | `envio.mais_de_um_arquivo` |
| corpo multipart quebrado | 400 | `envio.multipart_invalido` |
| mesma chave com conteúdo diferente | 409 | `documento.conteudo_diferente` |
| arquivo acima de 1 MiB | 413 | `envio.arquivo_grande_demais` |
| envio que não é `multipart/form-data` (`application/x-www-form-urlencoded`, `multipart/mixed`, JSON, texto ou sem tipo) | 415 | `envio.nao_multipart` |
| XML mal formado | 422 | `xml.malformado` |
| XML com DTD ou entidade externa | 422 | `xml.dtd_proibido` |
| raiz ou namespace desconhecidos, XML de evento, CT-e OS | 422 | `xml.raiz_desconhecida` |
| modelo diferente de 55 (NF-e) ou 57 (CT-e) | 422 | `xml.modelo_nao_aceito` |
| campo obrigatório ausente | 422 | `xml.campo_ausente` |
| campo fora do formato | 422 | `xml.campo_invalido` |
| acima do limite de envios do cliente | 429, com `Retry-After` em segundos | `envio.limite_excedido` |

O `detail` do 422 cita o caminho do campo e a regra, nunca o valor: `"Campo NFe/infNFe/ide/dhEmi fora do formato (data e hora com fuso)."`. Nenhum erro traz o conteúdo do XML, CPF, CNPJ, chave de acesso ou nome.

Exemplo de 429:

```json
{
  "type": "https://tools.ietf.org/html/rfc6585#section-4",
  "title": "Too Many Requests",
  "status": 429,
  "detail": "Limite de envios por minuto excedido.",
  "code": "envio.limite_excedido",
  "traceId": "00-…-00"
}
```

com o cabeçalho `Retry-After: 37`.

### Ordem das verificações

1. autenticação e escopo (401, 403);
2. limite de envios do cliente (429);
3. tipo do pedido e leitura do multipart (415, 400, 413);
4. leitura e validação do XML (422);
5. procura da chave: reenvio (200) ou conflito (409);
6. gravação.

### Alterado pela 005

O 415 vale para todo tipo de conteúdo que não seja `multipart/form-data`, inclusive `application/x-www-form-urlencoded`, que antes caía no 400 `envio.arquivo_ausente`. O OpenAPI do envio passou a declarar o arquivo multipart e as respostas (`specs/005-qualidade-e-performance/contracts/http.md`).
