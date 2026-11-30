# Medição das features

Gerada por `dotnet run tools/metricas.cs -- --atualizar`. Não edite à mão. As transcrições do Claude Code ficam só na máquina de quem desenvolveu e não são publicadas; este arquivo traz apenas números e nomes de feature.

## Definições

- **Token**: a contagem que o Claude Code grava em cada resposta do agente, em quatro tipos: entrada, saída, criação de cache e leitura de cache. Uma resposta aparece em mais de uma linha da transcrição, e conta uma vez só, com o maior valor de cada campo. O resumo gerado pela compactação de uma sessão não é uma resposta nova e não soma nada.
- **Auxiliares**: tokens dos agentes auxiliares (subagentes), lidos dos arquivos próprios deles. Entram no total da feature e aparecem separados; o tempo deles não entra no tempo do agente.
- **Mensagem humana**: uma mensagem da pessoa, contada na feature da branch em que ela foi enviada (a mensagem que abre uma feature pertence à branch anterior). Não são mensagens humanas as de sistema, os resultados de ferramenta nem o resumo de compactação.
- **Turno**: da mensagem humana até a última mensagem do agente ou da ferramenta antes da mensagem humana seguinte.
- **Tempo do agente**: a duração do turno, somada por intervalos entre eventos consecutivos, cada um à feature do evento em que termina (um turno pode atravessar branches). Só a sessão principal conta; uma aprovação pedida no meio do turno entra aqui.
- **Espera humana**: o intervalo entre o fim de um turno e a mensagem humana seguinte, quando é de até 30 minutos, somado à feature em que o turno terminou.
- **Ocioso**: o mesmo intervalo, quando passa de 30 minutos. Não entra no tempo do agente nem na espera humana.
- **Feature de uma mensagem**: a branch `NNN-nome` registrada na mensagem vira a feature `NNN`. Uma mensagem sem branch herda a da mensagem anterior do mesmo arquivo. Qualquer outra branch (`main`, branches de documentação) cai em "fora de feature".
- **Sessões ao mesmo tempo**: tempo e espera são somados por sessão, e não por relógio de parede.
- **Sem transcrição**: nenhuma mensagem da feature nas transcrições lidas. Não quer dizer zero.

## Por feature

| Feature | Entrada | Saída | Cache criado | Cache lido | Auxiliares | Total | Tempo do agente (min) | Espera humana (min) | Ocioso (min) | Mensagens humanas |
|---|---|---|---|---|---|---|---|---|---|---|
| 000 | 148 | 153475 | 240238 | 14021236 | 11478317 | 25893414 | 25,3 | 11,5 | 0,0 | 4 |
| 001 | 496 | 347377 | 484553 | 128166287 | 2052236 | 131050949 | 53,8 | 7,5 | 0,0 | 14 |
| 002 | 308 | 255731 | 1365527 | 62242017 | 0 | 63863583 | 48,6 | 2,1 | 260,1 | 4 |
| 003 | 226 | 208396 | 270144 | 47119971 | 0 | 47598737 | 37,2 | 5,5 | 0,0 | 6 |
| 004 | 314 | 295101 | 1231507 | 99685404 | 0 | 101212326 | 100,8 | 34,7 | 0,0 | 11 |
| 005 | 392 | 264640 | 646258 | 67405644 | 0 | 68316934 | 90,9 | 27,8 | 0,0 | 6 |
| 006 | 120 | 129616 | 168217 | 38309819 | 0 | 38607772 | 27,7 | 0,0 | 0,0 | 0 |
| fora de feature | 74 | 19618 | 361721 | 8345191 | 0 | 8726604 | 4,1 | 3,4 | 0,0 | 7 |

Linhas ilegíveis ignoradas: 0
