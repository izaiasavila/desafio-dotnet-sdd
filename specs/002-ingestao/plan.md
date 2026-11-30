# Plano de implementação: Ingestão de documentos

**Branch**: `002-ingestao` | **Data**: 2026-11-30 | **Spec**: [spec.md](spec.md)

**Entrada**: especificação da feature em `/specs/002-ingestao/spec.md`

**Nota**: este plano foi preenchido pelo comando `/speckit-plan`.

## Resumo

O sistema passa a receber o XML de uma NF-e, de um CT-e ou de uma NFS-e, validar, gravar uma vez só e guardar um evento na mesma transação. O XML fica cifrado com AES-256-GCM, o CPF só existe fora dele como valor de busca (HMAC) e forma mascarada, e um limite por cliente protege o banco. A pesquisa ([research.md](research.md)) não acrescenta nenhum pacote: cifra, HMAC, XML e limitador de taxa vêm no framework. O desenho segue as decisões de `docs/arquitetura.md` e dos ADRs 4 a 10, 15 a 19, e esta feature ratifica os ADRs 6 e 17.

## Referências lidas

- `docs/desafio.md`: R1, R2, R3 (só o evento gravado), R6, R7.
- `.specify/memory/constitution.md`: versão 1.1.0.
- `docs/arquitetura.md`: Dados guardados, Contrato público, Evento, Segurança, Regras fiscais, Erros, Concorrência e integridade, Testes.
- `ROADMAP.md`: feature 002-ingestao. Ratifica os ADRs 6 e 17.
- `docs/adr/`: ADR 4, 5, 6, 7, 8, 9, 10, 15, 16, 17, 18 e 19.

## Technical Context

Contexto técnico.

Fonte: `docs/arquitetura.md`, seção "Stack", e [research.md](research.md).

**Linguagem/versão**: C# no .NET 10, SDK fixado em `global.json`

**Dependências principais**: as da 001. Nenhum pacote novo. `System.Security.Cryptography`, `System.Xml.Linq` e o limitador de taxa do ASP.NET Core vêm no framework

**Armazenamento**: PostgreSQL, três tabelas novas (`documents`, `document_contents`, `outbox_messages`) por uma migration

**Mensageria**: nenhuma. O evento só é gravado. A publicação é da 004

**Testes**: NUnit, FluentAssertions, NSubstitute, Testcontainers, NetArchTest, como na 001

**Plataforma alvo**: Linux, macOS e Windows para quem desenvolve

**Tipo de projeto**: web-service (só a API nesta feature)

**Metas de desempenho**: sem meta própria. O desempenho do envio é medido na 005. O limite do arquivo é de 1 MiB

**Restrições**: nenhum segredo no repositório; nada de XML, chave de acesso, CPF, CNPJ, nome ou chave de cifra em log ou em mensagem de erro; o evento sem dado pessoal

**Escala/escopo**: 1 endpoint, 3 tabelas, 1 migration, 3 XMLs de exemplo, 4 chaves de configuração, 2 tipos de erro novos

## Constitution Check

Verificação da constitution.

*GATE: precisa passar antes da pesquisa da Phase 0. Reavalie depois do design da Phase 1.*

| Princípio | Como esta feature cumpre | Status |
|-----------|--------------------------|--------|
| I. Especificação primeiro | Todo FR cita a origem. O que a spec não pede fica de fora: `updated_at`, `deleted_at` e a versão nascem na 003, e o índice dos eventos pendentes na 004 | Passa |
| II. Teste primeiro e rastreabilidade | Cada história tem testes antes do código, com o vermelho registrado. Todo FR terá `[Property("Requisito", "002/FR-xxx")]` | Passa |
| III. Segurança desde o desenho | CPF só como HMAC e forma mascarada, XML cifrado, chaves fora do repositório, DTD proibido, logs sem dado pessoal, teste de varredura do banco e dos logs | Passa |
| IV. Camadas com inversão de dependência | O Domain ganha as regras sem pacote externo. A Application define as portas, e a Infrastructure as implementa. Os testes de camada da 001 continuam valendo | Passa |
| V. Simplicidade | Nenhum pacote novo, nenhum projeto novo, nenhum padrão novo. Duas decisões descartadas por YAGNI em `research.md` (R1, R5) | Passa |
| VI. Concorrência e integridade | Teste de 10 envios simultâneos em 20 repetições, e teste de falha injetada na gravação | Passa |
| VII. Evidência real | A pessoa que desenvolve roda build, testes, formato, auditoria e rastreabilidade, e o PR traz as saídas reais | Passa |

Reavaliação depois do design da Phase 1: sem mudança. O desenho de `data-model.md` e de `contracts/` não acrescentou projeto, pacote nem processo.

## Descobertas

| Descoberta | O que docs/arquitetura.md diz | Decisão proposta | ADR proposto |
|------------|-------------------------------|------------------|--------------|
| A feature precisa de dois tipos de erro que o ADR 5 não tem: arquivo grande demais (413) e tipo de pedido não aceito (415) | A tabela de erros do ADR 5 termina em 429. A seção "Erros" da arquitetura já lista o 413 e o 415 | Acrescentar `413` e `415` à tabela do ADR 5 e ao mapeamento da Api | ajuste do ADR 5 |
| A tabela "Dados guardados" atribui à 002 as datas de alteração e de exclusão e a versão do documento | "recebido em, alterado em, excluído em, versão: 002" | Mover "alterado em, excluído em e versão" para a 003, que é quem os usa. A 002 guarda só "recebido em" | ajuste de `docs/arquitetura.md`, sem ADR |
| O corpo acima do limite do servidor chega como `BadHttpRequestException`, e o tratador global da 001 o trataria como 500 | A seção "Erros" diz 413 em ProblemDetails e não prevê esse caminho | O tratador converte a exceção para ProblemDetails com o status dela, sem detalhe interno | nenhum: detalhe do tratador, dentro do ADR 16 |
| ADR 6 e ADR 17 estão propostos | | Ratificar os dois ao fim. O ADR 6 registra que a chave de documento excluído responde 409 só quando a exclusão existir, na 003. O ADR 17 registra que o limite fica depois da autorização e que 401 e 403 não contam | ratificação dos ADRs 6 e 17 |

## Project Structure

Estrutura do projeto.

### Documentação (desta feature)

```text
specs/002-ingestao/
├── plan.md              # Este arquivo (saída do /speckit-plan)
├── research.md          # Saída da Phase 0 (/speckit-plan)
├── data-model.md        # Saída da Phase 1 (/speckit-plan)
├── quickstart.md        # Saída da Phase 1 (/speckit-plan)
├── contracts/           # Saída da Phase 1 (/speckit-plan)
│   ├── http.md
│   └── configuracao.md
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
│   └── Documents/                      # Document, DocumentType, DocumentStatus, CpfCnpj, AccessKey, Uf, Money
├── FiscalDocuments.Application/
│   ├── Documents/
│   │   ├── ReceiveDocument/            # comando, handler e resultado
│   │   └── Ports/                      # leitor de XML, protetor, hasher, armazenamento, evento
│   └── Results/ErrorType.cs            # + PayloadTooLarge e UnsupportedMediaType
├── FiscalDocuments.Infrastructure/
│   ├── Xml/                            # leitor dos três leiautes
│   ├── Security/                       # cifra AES-GCM, HMAC e as opções de chave
│   └── Persistence/                    # configurações do EF, armazenamento, migration Ingestao
└── FiscalDocuments.Api/
    ├── Documents/                      # DocumentEndpoints
    ├── RateLimiting/                   # limite de envios por cliente
    ├── Configuration/                  # opções e validadores das chaves e do limite
    ├── Errors/                         # + 413, 415 e BadHttpRequestException
    └── Program.cs                      # + registros e o limitador

tests/
├── FiscalDocuments.UnitTests/          # objetos de valor, leitor, cifra, HMAC, caso de uso, exemplos
├── FiscalDocuments.IntegrationTests/   # Documents/: envio, reenvio, concorrência, erros, limite, segredos, atomicidade
├── Shared/                             # XmlSamples.cs, ligado aos dois projetos de teste
└── FiscalDocuments.ArchitectureTests/  # sem arquivo novo; as regras da 001 cobrem a feature

docs/exemplos/                          # nfe.xml, cte.xml, nfse.xml
```

**Decisão de estrutura**: segue `docs/arquitetura.md`. O Domain deixa de ser vazio: nasce com os objetos de valor e a entidade do documento.

## Complexity Tracking

Registro de complexidade.

> Preencha SOMENTE se a Constitution Check tiver exceções que precisam de justificativa

Nenhuma exceção. Nenhum projeto, pacote ou processo foi acrescentado.
