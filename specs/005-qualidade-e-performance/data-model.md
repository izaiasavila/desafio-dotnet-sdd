# Modelo de dados: Qualidade e performance

A feature não cria tabela nem migration. Este documento descreve os dados que a carga cria e usa e o formato dos resultados.

## Massa inicial

Gerada por `MassGenerator` a partir de uma semente fixa e gravada pelo caso de uso de envio (R2 e R3 da pesquisa).

| Campo | Regra |
|---|---|
| quantidade | 100.000 documentos, configurável por `--quantidade` para os testes |
| tipo | 70% NF-e, 20% CT-e e 10% NFS-e |
| UF do emitente | 12 UFs, distribuídas por peso |
| emitente | 6.000 emitentes, metade CNPJ e metade CPF, com dígito verificador válido |
| destinatário | CNPJ ou CPF, com dígito verificador válido; 5% dos documentos sem destinatário |
| emissão | de 2026-04-01 a 2026-04-30, distribuída por dia |
| valor | de 10,00 a 9.999,99, com duas casas |
| número e série | número único por tipo, série 1 |
| chave de acesso | a que o construtor de exemplo calcula, única pelo número |

Depois do último envio: todos os eventos de `outbox_messages` ficam com `sent_at` preenchido, e `daily_summaries` e `summarized_documents` ficam vazias.

## Dados dos envios da carga

| Campo | Regra |
|---|---|
| tipo | NF-e |
| emissão | 2027-01-15T12:00:00-03:00, dia que não existe na massa |
| número | `numeroDoUsuario * 100000 + iteração`, único por usuário e iteração |
| valor | de 10,00 a 509,99, em centavos inteiros, para a soma ser exata |
| emitente e UF | 1 emitente fictício fixo e a UF `PE` |

## Resultado da carga

Arquivo de trabalho `resultado-carga.json` (na pasta temporária da execução, apagado no fim), escrito por `handleSummary` do k6.

| Campo | Significado |
|---|---|
| `cenarios.<nome>.p95` | p95 em milissegundos |
| `cenarios.<nome>.erro` | taxa de erro, de 0 a 1 |
| `cenarios.<nome>.limiteP95` | o limite da arquitetura |
| `cenarios.<nome>.aprovado` | `true` se p95 e erro dentro dos limites |
| `envios.aceitos` | quantidade de respostas 201 do cenário de envio |
| `envios.centavos` | soma dos valores dos 201, em centavos |

A evidência `carga.txt` é a leitura deste arquivo em colunas, mais a descrição da máquina e o resultado da integridade (contracts/carga.md).

## Matriz requisito → prova

Formato em `contracts/matriz.md`. Chave: o identificador `NNN/FR-xxx`. Valor: a lista de provas, cada uma com o tipo (`teste`, `carga` ou `verificação`) e o local.
