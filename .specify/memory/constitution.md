# Constitution do desafio-dotnet-sdd

Regras que valem para todo o projeto, com a forma de verificar cada uma. O desenho do sistema
está em `docs/arquitetura.md` e não é repetido aqui.

Neste documento, DEVE e NÃO DEVE equivalem a MUST e MUST NOT na terminologia do Spec Kit:
violar um deles é CRITICAL no `/speckit-analyze` e no `/speckit-converge`. DEVERIA equivale a
SHOULD e admite exceção justificada no plano.

## Princípios

### I. Especificação primeiro

- Toda mudança de comportamento DEVE começar na spec da feature, em `specs/NNN-*/spec.md`.
- O código NÃO DEVE implementar o que nenhuma spec pede.
- Cada requisito funcional (FR) DEVE citar a origem: o item do enunciado que atende (R1 a R9,
  O1, O2, E1 a E5) ou o ADR que o motiva, quando o enunciado não pede.
- As fontes de uma feature são só os donos listados no `CLAUDE.md`. Uma divergência entre eles
  DEVE ser corrigida primeiro no dono.

Verificação: `/speckit-analyze` sem CRITICAL antes de implementar; `/speckit-converge` em
"Converged" antes do PR; o PR lista os FR atendidos.

### II. Teste primeiro e rastreabilidade

- Toda user story DEVE ter testes, escritos antes do código: o teste é escrito, roda e falha,
  e só então a implementação começa.
- O identificador de um requisito é `NNN/FR-xxx`, com o número da feature, por exemplo
  `002/FR-012`.
- Todo FR DEVE ter evidência executável:
  - teste NUnit com `[Property("Requisito", "002/FR-012")]`, um atributo por requisito
    coberto; ou
  - para FR verificado por carga, o comentário `Requisito: 005/FR-003` no script k6 que o
    mede, com o limite que faz o script falhar; ou
  - para o que não cabe num teste, como as instruções de rodar o projeto, um comando de
    verificação declarado em `specs/NNN-*/verificacoes.txt`, que o script de rastreabilidade
    executa com `--executar-verificacoes` e que passa com código de saída 0.
- Os critérios de sucesso (SC) e os cenários de aceite DEVEM ser cobertos pelos testes que os
  citam na descrição da tarefa. O script de rastreabilidade confere só os FR.
- Um teste existente NÃO DEVE ser alterado para fazer uma implementação passar. Se o teste
  está errado, a spec muda primeiro, e o PR lista cada teste existente alterado com a mudança
  de spec que o justifica.

Verificação: o script `tools/rastreabilidade.cs` falha se algum FR de `specs/` não tiver
evidência e executa os comandos de verificação declarados; revisão do PR pela lista de testes alterados.

Rationale: o estudo de caso mede retrabalho. Teste ajustado para passar esconde retrabalho e
esconde defeito.

### III. Segurança desde o desenho

- Dado pessoal (CPF, nome, endereço) NÃO DEVE aparecer em log, evento ou fila. A chave de
  acesso e o CPF/CNPJ também não, porque podem conter CPF.
- No banco, fora do XML cifrado, o CPF DEVE existir só como HMAC e forma mascarada, inclusive
  dentro da chave de acesso (ADR 8).
- As respostas da API DEVEM mostrar o CPF e a chave que contém CPF só mascarados. O CPF
  inteiro sai só no download do XML, com o escopo próprio (ADR 13).
- A política de autorização padrão DEVE negar. Todo endpoint de `/api` DEVE declarar o escopo
  que exige.
- Chaves de cifra e de HMAC NÃO DEVEM estar no repositório. A única exceção a segredos no
  repositório é a credencial padrão dos contêineres locais descartáveis (`docs/arquitetura.md`,
  seção "Segurança").
- A leitura de XML DEVE proibir DTD e resolução externa.

Verificação: teste que fixa os campos do evento; teste que captura os logs de um fluxo
completo e procura o CPF e o CNPJ enviados; teste que percorre os endpoints registrados e
exige escopo em todo `/api`; checklist de segurança nas features 002 e 003.

### IV. Camadas com inversão de dependência

- As referências entre projetos DEVEM seguir a tabela da seção "Camadas" de
  `docs/arquitetura.md`. O Domain não depende de nada, e a Application não referencia
  ASP.NET Core, EF Core, Npgsql nem RabbitMQ.

Verificação: testes de arquitetura com NetArchTest, que rodam com os demais testes.

### V. Simplicidade

- A solução DEVE fazer o que o enunciado e a spec pedem, do jeito mais simples que cumpre os
  outros princípios (KISS e YAGNI).
- Projeto, processo ou tecnologia fora de `docs/arquitetura.md`, e decisão que contrarie
  a arquitetura ou um ADR, DEVEM ser justificados na tabela Complexity Tracking do plano e
  virar ADR. O detalhe local de uma feature nasce no plano, sem ADR.
- NÃO DEVEM ser adotados sem uma spec que peça: OpenTelemetry, Respawn, .NET Aspire,
  MassTransit, contador de tentativas ou fila de erro no outbox, health check de atraso do
  outbox, versionamento de API.

Verificação: Constitution Check do `/speckit-plan`; revisão do PR.

### VI. Concorrência e integridade

- Toda escrita que pode acontecer ao mesmo tempo em dois pedidos ou dois processos DEVE ter
  teste de integração com concorrência real, contra PostgreSQL e RabbitMQ de verdade. Os casos
  estão em `docs/arquitetura.md`, seção "Concorrência e integridade".
- Um evento ou mensagem repetida NÃO DEVE alterar o resultado.
- Nenhum dado de entrada DEVE chegar ao banco sem passar pelas regras do domínio. Valor fora
  do limite responde 4xx, nunca 500.

Verificação: os testes da seção citada, exigidos nas tarefas da feature indicada nela.

### VII. Evidência real

- Um resultado DEVE ser comprovado pela saída real do comando: `dotnet build`, `dotnet test`,
  `dotnet format --verify-no-changes` e a auditoria de vulnerabilidades.
- A análise do agente (`/speckit-analyze`, `/speckit-converge`, revisão de código) NÃO DEVE
  substituir a execução.
- O PR DEVE trazer a saída real desses comandos. O projeto não tem CI em GitHub Actions.

Verificação: o PR não sai de rascunho sem as saídas.

## Restrições de tecnologia

- A stack é a de `docs/arquitetura.md`, seção "Stack". Trocar um item é descoberta e pede ADR.
- Versões fixadas, licenças aprovadas e auditoria de vulnerabilidades seguem o ADR 21. Um
  pacote fora da lista de licenças do ADR 21 NÃO DEVE entrar.
- Build sem avisos (`TreatWarningsAsErrors`) e formatação conferida por
  `dotnet format --verify-no-changes`.
- Nenhum dado pessoal real no repositório. Os XMLs de exemplo são fictícios, e CPF e CNPJ de
  teste são sequências com dígito verificador válido.
- Idioma: português do Brasil em specs, planos, tarefas, ADRs, documentação, mensagens de
  commit e PRs. Commits em Conventional Commits, descrição no imperativo. Código, nomes de
  tipos e contrato da API em inglês.

## Fluxo de desenvolvimento e gates de qualidade

Cada feature segue este fluxo:

1. `/speckit-specify` e `/speckit-clarify`. Gate 1: a pessoa aprova a spec.
2. `/speckit-plan`, `/speckit-checklist` nas features com risco (`ROADMAP.md`),
   `/speckit-tasks` e `/speckit-analyze`. Gate 2: a pessoa libera a implementação.
3. `/speckit-implement` por fase e `/speckit-converge` até "Converged".
4. Validação real (princípio VII).
5. PR. Gate 3: a pessoa revisa e faz o merge no GitHub.

Regras do fluxo:

- O agente NÃO DEVE passar por um gate sem aprovação explícita da pessoa, nem fazer merge.
- A `main` DEVE receber mudanças só por PR, com merge commit.
- Commits e PRs DEVEM levar a atribuição de IA, com datas reais. O histórico da `main` NÃO
  DEVE ser reescrito.
- Toda intervenção humana DEVE ser registrada em `docs/estudo-de-caso/intervencoes.md`, e os
  prompts relevantes em `docs/estudo-de-caso/prompts.md`.
- Um ADR proposto (status "Proposto") é ratificado ou ajustado no PR da feature que o
  implementa.

Uma feature está concluída quando: todo FR tem evidência (princípio II) e ela passa; os
cenários de aceite passam; `/speckit-analyze` não tem CRITICAL; `/speckit-converge` diz
"Converged"; o build não tem avisos; o format está limpo; a auditoria não acha vulnerabilidade;
as intervenções estão registradas; a linha da feature está em
`docs/estudo-de-caso/metricas.md`; e os três gates foram cumpridos.

O passo 000 é documental e não tem código, build nem testes. O aceite dele é o merge do PR pela
pessoa, que ratifica esta constitution, `docs/arquitetura.md`, o `ROADMAP.md` e os ADRs
aceitos.

## Governança

Esta constitution prevalece sobre qualquer outra prática do projeto. A tabela de donos de cada
pergunta está no `CLAUDE.md`.

Emendas:

- Uma emenda DEVE vir num PR aprovado pela pessoa, com o relatório de impacto do
  `/speckit-constitution` na descrição do PR.
- Versão semântica: MAJOR quando um princípio é removido ou redefinido de forma incompatível;
  MINOR quando um princípio ou seção é acrescentado ou ampliado; PATCH para redação.
- Uma emenda registra a data em "Última emenda" e conta como intervenção no estudo de caso.

Conformidade: todo `/speckit-plan` preenche a Constitution Check com uma linha por princípio,
e todo PR é revisado contra esta constitution.

**Versão**: 1.1.0 | **Ratificada**: 2026-11-30 | **Última emenda**: 2026-11-30
