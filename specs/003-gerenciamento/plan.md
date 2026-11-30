# Plano de implementação: Gerenciamento de documentos

**Branch**: `003-gerenciamento` | **Data**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Entrada**: especificação da feature em `/specs/003-gerenciamento/spec.md`

**Nota**: este plano foi preenchido pelo comando `/speckit-plan`.

## Resumo

O sistema passa a consultar e manter os documentos que a 002 grava: lista paginada com filtros, detalhe com `ETag`, download do XML decifrado, alteração do status com concorrência otimista e exclusão sem apagar a linha. Os filtros por CPF, CNPJ e chave comparam os valores de busca (HMAC) que a 002 já guarda, a versão é a coluna de sistema `xmin` do PostgreSQL, e uma migration acrescenta duas datas e os índices da lista. A pesquisa ([research.md](research.md)) não acrescenta nenhum pacote. O desenho segue `docs/arquitetura.md` e os ADRs 6, 7, 8, 13 a 16, e esta feature ratifica o ADR 14.

## Referências lidas

- `docs/desafio.md`: R4, R6, R9.
- `.specify/memory/constitution.md`: versão 1.1.0.
- `docs/arquitetura.md`: Dados guardados, Contrato público, Segurança, Erros, Concorrência e integridade, Limites de desempenho.
- `ROADMAP.md`: feature 003-gerenciamento. Ratifica o ADR 14.
- `docs/adr/`: ADR 5, 6, 7, 8, 13, 14, 15, 16 e 17.
- `specs/001-fundacao` e `specs/002-ingestao`: o que já existe (escopos, erros, tabelas, protetor, hasher).

## Technical Context

Contexto técnico.

Fonte: `docs/arquitetura.md`, seção "Stack", e [research.md](research.md).

**Linguagem/versão**: C# no .NET 10, SDK fixado em `global.json`

**Dependências principais**: as da 001 e da 002. Nenhum pacote novo

**Armazenamento**: PostgreSQL. Uma migration (`Gerenciamento`) acrescenta `updated_at` e `deleted_at` a `documents` e cinco índices. A versão é a coluna de sistema `xmin`, sem coluna nova

**Mensageria**: nenhuma. O Worker e a publicação são da 004

**Testes**: NUnit, FluentAssertions, NSubstitute, Testcontainers, NetArchTest, como nas features anteriores

**Plataforma alvo**: Linux, macOS e Windows para quem desenvolve

**Tipo de projeto**: web-service (só a API)

**Metas de desempenho**: as de `docs/arquitetura.md`, seção "Limites de desempenho", medidas na 005. Esta feature entrega os índices que sustentam a lista e uma consulta só para os itens e outra para o total

**Restrições**: o CPF e a chave com CPF nunca saem inteiros fora do download do XML; nada de XML, chave, CPF, CNPJ, nome, chave de cifra ou valor de filtro em log ou em mensagem de erro; os dados fiscais não mudam depois de gravados

**Escala/escopo**: 5 endpoints, 1 migration, 5 índices, 0 chaves de configuração novas, 0 tipos de erro novos

## Constitution Check

Verificação da constitution.

*GATE: precisa passar antes da pesquisa da Phase 0. Reavalie depois do design da Phase 1.*

| Princípio | Como esta feature cumpre | Status |
|-----------|--------------------------|--------|
| I. Especificação primeiro | Todo FR cita a origem. Fora do escopo ficam ordenação escolhida, filtro por status e busca parcial, que a spec não pede | Passa |
| II. Teste primeiro e rastreabilidade | Cada história tem testes antes do código, com o vermelho registrado. Todo FR terá `[Property("Requisito", "003/FR-xxx")]` | Passa |
| III. Segurança desde o desenho | Escopo por operação, CPF e chave mascarados, valor de busca em vez de CPF, nenhum valor de filtro em log ou erro, XML decifrado só com `documents:xml`, teste de varredura de logs e respostas | Passa |
| IV. Camadas com inversão de dependência | Consultas e alteração nascem em casos de uso na Application, com portas que a Infrastructure implementa. O Domain ganha a regra da transição de status | Passa |
| V. Simplicidade | Nenhum pacote, projeto ou padrão novo. Paginação por deslocamento, sem cursor, porque a spec pede total de páginas (R2 e R3 de `research.md`) | Passa |
| VI. Concorrência e integridade | Testes de `PATCH` com `PATCH` e de `PATCH` com `DELETE`, 20 repetições cada, e a exclusão que não sobrescreve o status | Passa |
| VII. Evidência real | A pessoa que desenvolve roda build, testes, formato, auditoria e rastreabilidade, e o PR traz as saídas reais | Passa |

Reavaliação depois do design da Phase 1: sem mudança. O desenho de `data-model.md` e de `contracts/` não acrescentou projeto, pacote nem processo.

## Descobertas

| Descoberta | O que docs/arquitetura.md diz | Decisão proposta | ADR proposto |
|------------|-------------------------------|------------------|--------------|
| O ADR 14 deixa em aberto a ordem das verificações do `PATCH` e o formato do `If-Match` | O contrato diz 412 com versão antiga, 428 sem `If-Match`, 410 para excluído | Ordem: 428, 404, 410, 412, 422. Aceitar só o valor exato do `ETag`; `*`, valor fraco ou ilegível respondem 412 | ratificação do ADR 14 |
| A 002 devolve 409 só para conteúdo diferente, e o ADR 6 prevê 409 para a chave de documento excluído | A tabela de reenvio do ADR 6 tem a linha, e a 002 a deixou para a 003 | O caso de uso de envio passa a consultar a exclusão e responder 409 `documento.excluido` | nenhum: cumpre o ADR 6 |
| A `ExistingDocument` da 002 não diz se o documento foi excluído | | Acrescentar `IsDeleted` com padrão `false`, para os testes da 002 continuarem compilando sem alteração | nenhum |
| O log de início de requisição do ASP.NET Core inclui a query string, onde o CPF do filtro viaja | "Logs: nunca CPF, CNPJ..." (Segurança) | Manter `Microsoft.AspNetCore` em `Warning` (já está) e provar com teste que um filtro por CPF não chega ao log | nenhum: confere o ADR 13 e a seção Segurança |
| A tabela "Dados guardados" da 002 já aponta "alterado em, excluído em e versão" para a 003 | | Nada a mover; a 003 cria as colunas | nenhum |

## Project Structure

Estrutura do projeto.

### Documentação (desta feature)

```text
specs/003-gerenciamento/
├── plan.md              # Este arquivo (saída do /speckit-plan)
├── research.md          # Saída da Phase 0 (/speckit-plan)
├── data-model.md        # Saída da Phase 1 (/speckit-plan)
├── quickstart.md        # Saída da Phase 1 (/speckit-plan)
├── contracts/           # Saída da Phase 1 (/speckit-plan)
│   └── http.md
├── checklists/
│   └── requirements.md
├── verificacoes.txt     # Verificações declaradas, se algum FR não couber num teste
└── tasks.md             # Saída da Phase 2 (/speckit-tasks; NÃO é criado pelo /speckit-plan)
```

### Código-fonte (raiz do repositório)

Projetos de `docs/arquitetura.md`, seção "Camadas". Só os arquivos novos ou alterados.

```text
src/
├── FiscalDocuments.Domain/
│   └── Documents/                      # DocumentStatus (+ Reviewed), regra da transição, AccessKey.IsValidFormat
├── FiscalDocuments.Application/
│   └── Documents/
│       ├── ListDocuments/              # consulta, validação dos filtros, handler, página
│       ├── GetDocument/                # detalhe
│       ├── GetDocumentXml/             # download decifrado
│       ├── ReviewDocument/             # alteração do status
│       ├── DeleteDocument/             # exclusão
│       ├── ReceiveDocument/            # + 409 para documento excluído
│       └── Ports/                      # IDocumentQueries, IDocumentCommands, ExistingDocument.IsDeleted
├── FiscalDocuments.Infrastructure/
│   └── Persistence/                    # consultas, alteração e exclusão; xmin; migration Gerenciamento
└── FiscalDocuments.Api/
    ├── Documents/                      # DocumentEndpoints: GET lista, GET detalhe, GET xml, PATCH, DELETE
    └── Errors/                         # sem tipo novo

tests/
├── FiscalDocuments.UnitTests/          # validação dos filtros, transição, handlers com portas falsas
├── FiscalDocuments.IntegrationTests/   # Documents/: lista, detalhe, XML, PATCH, DELETE, concorrência, escopos, log
└── FiscalDocuments.ArchitectureTests/  # sem arquivo novo
```

**Decisão de estrutura**: segue `docs/arquitetura.md`. Nenhum projeto novo. Cada caso de uso tem a sua pasta, como o `ReceiveDocument` da 002.

## Complexity Tracking

Registro de complexidade.

> Preencha SOMENTE se a Constitution Check tiver exceções que precisam de justificativa

Nenhuma exceção. Nenhum projeto, pacote ou processo foi acrescentado.
