# Contrato HTTP: Gerenciamento de documentos

Cinco endpoints novos sobre `/api/documents`, no formato de erro único da 001 (`specs/001-fundacao/contracts/http.md`), com o campo `code` para quem integra testar. O `POST` é da 002 (`specs/002-ingestao/contracts/http.md`). Todos exigem token e o escopo indicado. Sem token, 401. Sem o escopo, 403.

## `GET /api/documents`

Escopo: `documents:read`. Parâmetros de consulta, todos opcionais:

| Parâmetro | Regra |
|---|---|
| `page` | 1 a 1.000.000. Padrão 1 |
| `pageSize` | 1 a 100. Padrão 20 |
| `type` | `Nfe`, `Cte` ou `Nfse` |
| `issuerUf` | uma das 27 UFs |
| `issueDateFrom`, `issueDateTo` | `AAAA-MM-DD`, inclusivas, pela data local da emissão |
| `issuer` | CPF ou CNPJ do emitente, com ou sem pontuação, completo |
| `recipient` | CPF ou CNPJ do segundo participante, com ou sem pontuação, completo |
| `accessKey` | chave de acesso inteira, sem o prefixo `NFe`, `CTe` ou `NFS` |

Ordem fixa: emissão do mais recente para o mais antigo, desempate pelo identificador. Não traz excluídos.

```json
{
  "items": [
    {
      "id": "0193c5a2-7b1e-7c3a-9d4f-5e6a7b8c9d0e",
      "type": "Nfe",
      "accessKey": "26260511222333000181550010000001231123456780",
      "number": "123",
      "series": "1",
      "issuedAt": "2026-05-10T17:30:00Z",
      "issueDate": "2026-05-10",
      "issuerDocument": "11222333000181",
      "issuerUf": "PE",
      "recipientDocument": "***.654.321-**",
      "totalAmount": 1500.00,
      "status": "Received",
      "receivedAt": "2026-11-30T10:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 57,
  "totalPages": 3
}
```

`recipientDocument` é `null` quando o documento não tem segundo participante com documento. O CPF e a chave que contém CPF vão mascarados. Uma página além da última responde 200 com `items` vazio e os totais corretos.

| Situação | Status | `code` |
|---|---|---|
| parâmetro fora do formato, página ou tamanho fora do limite, período invertido | 400, com `errors` por parâmetro | `consulta.parametro_invalido` |

O `errors` cita o nome do parâmetro e a regra, nunca o valor. A lista e o detalhe respondem com `Cache-Control: private`.

## `GET /api/documents/{id}`

Escopo: `documents:read`. 200 com o mesmo objeto de um item da lista, mais `updatedAt` (nulo até a primeira alteração), e o cabeçalho `ETag: "<versão>"`.

| Situação | Status | `code` |
|---|---|---|
| documento não existe | 404 | `documento.nao_encontrado` |
| o `id` não é um identificador válido | 404, do roteador, em ProblemDetails e sem `code` | |
| documento excluído | 410 | `documento.excluido` |

## `GET /api/documents/{id}/xml`

Escopo: `documents:xml`. 200 `application/xml`, `Content-Disposition` com o arquivo `<id>.xml`, `Cache-Control: no-store`, e o corpo é o XML exatamente como foi enviado.

| Situação | Status | `code` |
|---|---|---|
| documento não existe | 404 | `documento.nao_encontrado` |
| documento excluído | 410 | `documento.excluido` |
| chave de cifra fora da configuração, ou conteúdo que não decifra | 500 | sem detalhe interno |

## `PATCH /api/documents/{id}`

Escopo: `documents:write`. Cabeçalho `If-Match: "<versão>"` obrigatório. Corpo:

```json
{ "status": "Reviewed" }
```

200 com o mesmo objeto do detalhe e o `ETag` novo.

| Situação | Status | `code` |
|---|---|---|
| corpo ilegível, com campo a mais ou status desconhecido | 400 | `documento.corpo_invalido` |
| sem `If-Match` | 428 | `documento.versao_obrigatoria` |
| documento não existe | 404 | `documento.nao_encontrado` |
| documento excluído, com qualquer versão | 410 | `documento.excluido` |
| `If-Match` que não é a versão atual, inclusive `*`, valor fraco ou ilegível | 412 | `documento.versao_desatualizada` |
| transição que não é `Received` para `Reviewed`, inclusive repetir o status | 422 | `documento.transicao_invalida` |

Ordem das verificações: escopo, corpo, `If-Match` ausente, existência, exclusão, versão, transição.

## `DELETE /api/documents/{id}`

Escopo: `documents:delete`. `If-Match` opcional. 204 sem corpo, inclusive se o documento já estava excluído. A linha e o XML cifrado continuam guardados, e o status não muda.

| Situação | Status | `code` |
|---|---|---|
| documento não existe | 404 | `documento.nao_encontrado` |
| `If-Match` informado e que não é a versão atual, com o documento ainda não excluído | 412 | `documento.versao_desatualizada` |

## Mudança no `POST /api/documents` (002)

| Situação | Status | `code` |
|---|---|---|
| a chave é de um documento excluído, com qualquer conteúdo | 409 | `documento.excluido` |

O `Location` do 201 passa a apontar para o `GET /api/documents/{id}`, que responde 200 para o documento recém-criado.

## Concorrência

- Dois `PATCH` da mesma versão: um recebe 200 e o outro, 412.
- `PATCH` e `DELETE` simultâneos: o documento termina excluído; o `PATCH` ou foi aplicado antes ou recebe 412 ou 410.
- O `DELETE` sem `If-Match` nunca sobrescreve um status gravado por um `PATCH` concorrente.

### Alterado pela 005

Um parâmetro de consulta fora do contrato responde 400 com o código `consulta.parametro_desconhecido`, sem repetir o nome nem o valor, depois do 401 e do 403 e antes da validação dos valores (ADR 22; `specs/005-qualidade-e-performance/contracts/http.md`). Antes, o parâmetro era ignorado.
