# Guia de validação: Entrega

## 1. O script de métricas

```bash
dotnet test --filter "FullyQualifiedName~MetricsScriptTests"
dotnet run tools/metricas.cs -- --atualizar
dotnet run tools/metricas.cs -- --commits
```

Esperado: os testes passam; `docs/estudo-de-caso/metricas-medicao.md` traz uma linha por feature e `metricas.md` fica sem "a medir" e sem "a contar no PR". Rodar duas vezes não muda nenhum arquivo. Numa pasta sem transcrições o script sai com 2.

## 2. A documentação

```bash
dotnet test tests/FiscalDocuments.ArchitectureTests --filter "FullyQualifiedName~DocumentationLinks|FullyQualifiedName~PublicRepository|FullyQualifiedName~CaseStudyNumbers"
```

Esperado: tudo passa, sem link quebrado, sem caminho de máquina e sem e-mail pessoal nos arquivos versionados, e com todo número da leitura nas fontes.

## 3. O README num clone novo

Clonar numa pasta sob `/Users` (o Docker precisa montá-la), sem os segredos da máquina, e seguir o README do começo ao fim com Docker e sem Docker. Esperado: cada comando responde como o README diz. Guardar a saída em `evidencias/`.

## 4. O fechamento

```bash
dotnet run tools/rastreabilidade.cs -- --executar-verificacoes
grep -c "feito" README.md
```

Esperado: todos os requisitos com evidência, as seis etapas como feitas no ROADMAP e no README.
