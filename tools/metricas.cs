// Soma, por feature, os tokens, o tempo do agente e a espera humana a partir das transcrições do Claude Code e completa
// docs/estudo-de-caso/metricas.md. Lê só campos de estrutura (branch, tipo, horário, contagem de tokens): nunca guarda nem
// mostra texto de mensagem, caminho de máquina, nome de usuário nem identificador de sessão.
// Uso: dotnet run tools/metricas.cs -- [--transcricoes <pasta>] [--ociosidade <minutos>] [--atualizar] [--commits] [--raiz <pasta>]
// Contrato: specs/006-entrega/contracts/metricas.md

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

var root = string.Empty;
string? transcriptsFolder = null;
var idleMinutes = 30;
var update = false;
var countCommits = false;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--raiz" when i + 1 < args.Length:
            root = Path.GetFullPath(args[++i]);
            break;
        case "--transcricoes" when i + 1 < args.Length:
            transcriptsFolder = args[++i];
            break;
        case "--ociosidade" when i + 1 < args.Length && int.TryParse(args[i + 1], CultureInfo.InvariantCulture, out var minutes) && minutes > 0:
            idleMinutes = minutes;
            i++;
            break;
        case "--atualizar":
            update = true;
            break;
        case "--commits":
            countCommits = true;
            break;
        default:
            Console.Error.WriteLine("Argumento desconhecido ou sem valor.");
            return 2;
    }
}

if (root.Length == 0)
{
    root = RunGit(Directory.GetCurrentDirectory(), "rev-parse", "--show-toplevel").Output.Trim();

    if (root.Length == 0)
    {
        Console.Error.WriteLine("Não encontrei a raiz do repositório; informe --raiz.");
        return 2;
    }
}

const string OutsideFeature = "fora de feature";
var features = new[] { "000", "001", "002", "003", "004", "005", "006" };
var caseStudyFolder = Path.Combine(root, "docs", "estudo-de-caso");
var metricsPath = Path.Combine(caseStudyFolder, "metricas.md");
var measurementPath = Path.Combine(caseStudyFolder, "metricas-medicao.md");

if (countCommits && !update)
{
    UpdateCommits();

    return 0;
}

// ---------- Entrada: só as transcrições da pasta indicada, fora do repositório ----------
var folder = Path.GetFullPath(transcriptsFolder ?? DefaultTranscriptsFolder());
var inside = Path.GetRelativePath(root, folder);

if (inside == "." || (!inside.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(inside)))
{
    Console.Error.WriteLine("A pasta de transcrições está dentro do repositório; o script não lê nada de lá. Aponte uma pasta fora dele.");

    return 2;
}

if (!Directory.Exists(folder))
{
    Console.Error.WriteLine("A pasta de transcrições não existe; nenhuma transcrição para medir.");

    return 2;
}

var mainFiles = Directory.GetFiles(folder, "*.jsonl").Order(StringComparer.Ordinal).ToList();
var auxiliaryFiles = Directory.GetDirectories(folder)
    .SelectMany(session => Directory.Exists(Path.Combine(session, "subagents")) ? Directory.GetFiles(Path.Combine(session, "subagents"), "*.jsonl") : [])
    .Order(StringComparer.Ordinal)
    .ToList();

if (mainFiles.Count == 0 && auxiliaryFiles.Count == 0)
{
    Console.Error.WriteLine("Nenhuma transcrição encontrada na pasta indicada.");

    return 2;
}

var totals = new Dictionary<string, Totals>(StringComparer.Ordinal);
var unreadable = 0;

// Uma resposta do agente aparece em mais de uma linha, todas com o mesmo usage: vale o maior valor de cada campo (research R2).
var responses = new Dictionary<string, Response>(StringComparer.Ordinal);
var responseOrder = 0;

foreach (var file in mainFiles)
{
    ReadFile(file, auxiliary: false);
}

foreach (var file in auxiliaryFiles)
{
    ReadFile(file, auxiliary: true);
}

foreach (var response in responses.Values)
{
    var entry = TotalsOf(response.Feature);

    if (response.Auxiliary)
    {
        entry.AuxiliaryTokens += response.Input + response.Output + response.CacheCreated + response.CacheRead;
    }
    else
    {
        entry.Input += response.Input;
        entry.Output += response.Output;
        entry.CacheCreated += response.CacheCreated;
        entry.CacheRead += response.CacheRead;
    }
}

var measurement = BuildMeasurement();
Console.Write(MeasurementTable());

if (update)
{
    Directory.CreateDirectory(caseStudyFolder);
    File.WriteAllText(measurementPath, measurement);
    UpdateCaseStudyTable();
    Console.WriteLine("Medição escrita em docs/estudo-de-caso/metricas-medicao.md");

    if (countCommits)
    {
        UpdateCommits();
    }
}

return 0;

// ---------- Leitura ----------
void ReadFile(string file, bool auxiliary)
{
    var events = new List<TurnEvent>();
    string? current = null;
    var pending = new List<(string Key, string? Branch)>();

    foreach (var line in File.ReadLines(file))
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            continue;
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(line);
        }
        catch (JsonException)
        {
            unreadable++;

            continue;
        }

        using (document)
        {
            var element = document.RootElement;

            if (element.ValueKind != JsonValueKind.Object)
            {
                unreadable++;

                continue;
            }

            var type = StringOf(element, "type");

            if (type is not ("user" or "assistant"))
            {
                continue;
            }

            var branch = StringOf(element, "gitBranch");

            if (branch is not null)
            {
                current = branch;
            }

            var feature = FeatureOf(current);

            if (type == "assistant" && element.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.Object
                && StringOf(message, "id") is { } id && message.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
            {
                var key = (auxiliary ? "a:" : "p:") + id;
                var sample = new Response(feature, auxiliary, responseOrder++, IntOf(usage, "input_tokens"), IntOf(usage, "output_tokens"), IntOf(usage, "cache_creation_input_tokens"), IntOf(usage, "cache_read_input_tokens"));
                responses[key] = responses.TryGetValue(key, out var existing) ? existing.MaxWith(sample) : sample;
            }

            if (auxiliary || BoolOf(element, "isSidechain") || BoolOf(element, "isCompactSummary"))
            {
                continue;
            }

            if (!DateTimeOffset.TryParse(StringOf(element, "timestamp"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var moment))
            {
                continue;
            }

            var human = type == "user" && !BoolOf(element, "isMeta") && !element.TryGetProperty("toolUseResult", out _);
            events.Add(new TurnEvent(moment, feature, human));
        }
    }

    Accumulate(events);
    pending.Clear();
}

// Mensagem humana, turno, tempo do agente, espera humana e ocioso (research R5). Só a sessão principal.
void Accumulate(List<TurnEvent> events)
{
    var humans = Enumerable.Range(0, events.Count).Where(index => events[index].Human).ToList();

    for (var turn = 0; turn < humans.Count; turn++)
    {
        var start = events[humans[turn]];
        var endIndex = turn + 1 < humans.Count ? humans[turn + 1] - 1 : events.Count - 1;
        var end = events[endIndex].Moment;
        TotalsOf(start.Feature).HumanMessages++;

        // Um turno pode atravessar branches (o agente mescla um PR e abre a feature seguinte no mesmo turno): cada
        // intervalo entre dois eventos vai para a feature do evento em que termina.
        for (var index = humans[turn] + 1; index <= endIndex; index++)
        {
            TotalsOf(events[index].Feature).AgentSeconds += Math.Max(0, (events[index].Moment - events[index - 1].Moment).TotalSeconds);
        }

        if (turn + 1 < humans.Count)
        {
            var gap = Math.Max(0, (events[humans[turn + 1]].Moment - end).TotalSeconds);
            var entry = TotalsOf(events[endIndex].Feature);

            if (gap <= idleMinutes * 60.0)
            {
                entry.WaitSeconds += gap;
            }
            else
            {
                entry.IdleSeconds += gap;
            }
        }
    }
}

Totals TotalsOf(string feature)
{
    if (!totals.TryGetValue(feature, out var entry))
    {
        totals[feature] = entry = new Totals();
    }

    return entry;
}

static string? StringOf(JsonElement element, string name) =>
    element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

static bool BoolOf(JsonElement element, string name) =>
    element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

static long IntOf(JsonElement element, string name) =>
    element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number) ? number : 0;

string FeatureOf(string? branch)
{
    var match = branch is null ? Match.Empty : Regex.Match(branch, @"^(\d{3})-");

    return match.Success && features.Contains(match.Groups[1].Value) ? match.Groups[1].Value : OutsideFeature;
}

// ---------- Saída ----------
static string Minutes(double seconds) => (seconds / 60.0).ToString("F1", CultureInfo.InvariantCulture).Replace('.', ',');

static string Millions(long tokens) => (tokens / 1_000_000.0).ToString("F1", CultureInfo.InvariantCulture).Replace('.', ',');

string MeasurementTable()
{
    var builder = new StringBuilder();
    builder.Append("| Feature | Entrada | Saída | Cache criado | Cache lido | Auxiliares | Total | Tempo do agente (min) | Espera humana (min) | Ocioso (min) | Mensagens humanas |\n");
    builder.Append("|---|---|---|---|---|---|---|---|---|---|---|\n");

    foreach (var feature in features.Append(OutsideFeature))
    {
        if (!totals.TryGetValue(feature, out var entry))
        {
            builder.Append("| ").Append(feature).Append(string.Concat(Enumerable.Repeat(" | sem transcrição", 10))).Append(" |\n");

            continue;
        }

        var all = entry.Input + entry.Output + entry.CacheCreated + entry.CacheRead + entry.AuxiliaryTokens;
        builder.Append(CultureInfo.InvariantCulture, $"| {feature} | {entry.Input} | {entry.Output} | {entry.CacheCreated} | {entry.CacheRead} | {entry.AuxiliaryTokens} | {all} | {Minutes(entry.AgentSeconds)} | {Minutes(entry.WaitSeconds)} | {Minutes(entry.IdleSeconds)} | {entry.HumanMessages} |\n");
    }

    return builder.ToString();
}

string BuildMeasurement()
{
    var builder = new StringBuilder();
    builder.Append("# Medição das features\n\n");
    builder.Append("Gerada por `dotnet run tools/metricas.cs -- --atualizar`. Não edite à mão. As transcrições do Claude Code ficam só na máquina de quem desenvolveu e não são publicadas; este arquivo traz apenas números e nomes de feature.\n\n");
    builder.Append("## Definições\n\n");
    builder.Append("- **Token**: a contagem que o Claude Code grava em cada resposta do agente, em quatro tipos: entrada, saída, criação de cache e leitura de cache. Uma resposta aparece em mais de uma linha da transcrição, e conta uma vez só, com o maior valor de cada campo. O resumo gerado pela compactação de uma sessão não é uma resposta nova e não soma nada.\n");
    builder.Append("- **Auxiliares**: tokens dos agentes auxiliares (subagentes), lidos dos arquivos próprios deles. Entram no total da feature e aparecem separados; o tempo deles não entra no tempo do agente.\n");
    builder.Append("- **Mensagem humana**: uma mensagem da pessoa, contada na feature da branch em que ela foi enviada (a mensagem que abre uma feature pertence à branch anterior). Não são mensagens humanas as de sistema, os resultados de ferramenta nem o resumo de compactação.\n");
    builder.Append("- **Turno**: da mensagem humana até a última mensagem do agente ou da ferramenta antes da mensagem humana seguinte.\n");
    builder.Append("- **Tempo do agente**: a duração do turno, somada por intervalos entre eventos consecutivos, cada um à feature do evento em que termina (um turno pode atravessar branches). Só a sessão principal conta; uma aprovação pedida no meio do turno entra aqui.\n");
    builder.Append(CultureInfo.InvariantCulture, $"- **Espera humana**: o intervalo entre o fim de um turno e a mensagem humana seguinte, quando é de até {idleMinutes} minutos, somado à feature em que o turno terminou.\n");
    builder.Append(CultureInfo.InvariantCulture, $"- **Ocioso**: o mesmo intervalo, quando passa de {idleMinutes} minutos. Não entra no tempo do agente nem na espera humana.\n");
    builder.Append("- **Feature de uma mensagem**: a branch `NNN-nome` registrada na mensagem vira a feature `NNN`. Uma mensagem sem branch herda a da mensagem anterior do mesmo arquivo. Qualquer outra branch (`main`, branches de documentação) cai em \"fora de feature\".\n");
    builder.Append("- **Sessões ao mesmo tempo**: tempo e espera são somados por sessão, e não por relógio de parede.\n");
    builder.Append("- **Sem transcrição**: nenhuma mensagem da feature nas transcrições lidas. Não quer dizer zero.\n\n");
    builder.Append("## Por feature\n\n");
    builder.Append(MeasurementTable());
    builder.Append('\n').Append("Linhas ilegíveis ignoradas: ").Append(unreadable).Append('\n');

    return builder.ToString();
}

void UpdateCaseStudyTable()
{
    if (!File.Exists(metricsPath))
    {
        return;
    }

    var lines = File.ReadAllText(metricsPath).ReplaceLineEndings("\n").Split('\n');

    for (var index = 0; index < lines.Length; index++)
    {
        var cells = RowCells(lines[index], out var feature);

        if (cells is null || feature is null || cells.Count < 11)
        {
            continue;
        }

        if (totals.TryGetValue(feature, out var entry))
        {
            var withoutCache = entry.Input + entry.Output;
            var all = withoutCache + entry.CacheCreated + entry.CacheRead + entry.AuxiliaryTokens;
            cells[8] = $"{Millions(withoutCache)} M de entrada e saída; {Millions(all)} M com cache";
            cells[9] = $"{Minutes(entry.AgentSeconds)} min";
            cells[10] = $"{Minutes(entry.WaitSeconds)} min";
        }
        else
        {
            cells[8] = cells[9] = cells[10] = "sem transcrição";
        }

        lines[index] = "| " + string.Join(" | ", cells) + " |";
    }

    File.WriteAllText(metricsPath, string.Join('\n', lines));
}

// ---------- Commits pelo git ----------
void UpdateCommits()
{
    if (!File.Exists(metricsPath))
    {
        Console.Error.WriteLine("docs/estudo-de-caso/metricas.md não existe; nada a completar.");

        return;
    }

    var main = RunGit(root, "rev-parse", "--verify", "--quiet", "main").ExitCode == 0 ? "main" : "master";
    var merges = RunGit(root, "log", "--first-parent", main, "--merges", "--format=%H%x09%s").Output
        .Split('\n', StringSplitOptions.RemoveEmptyEntries);
    var lines = File.ReadAllText(metricsPath).ReplaceLineEndings("\n").Split('\n');

    for (var index = 0; index < lines.Length; index++)
    {
        var cells = RowCells(lines[index], out var feature);

        if (cells is null || feature is null || cells.Count < 11)
        {
            continue;
        }

        var count = CommitsOf(feature, main, merges);

        if (count is not null)
        {
            cells[1] = count.Value.ToString(CultureInfo.InvariantCulture);
            lines[index] = "| " + string.Join(" | ", cells) + " |";
        }
    }

    File.WriteAllText(metricsPath, string.Join('\n', lines));
    Console.WriteLine("Commits completados em docs/estudo-de-caso/metricas.md");
}

int? CommitsOf(string feature, string main, string[] merges)
{
    foreach (var merge in merges)
    {
        var parts = merge.Split('\t', 2);

        // Os merges dos PRs 1 e 2 têm o número da feature no assunto, entre parênteses ("(passo 000)", "(001)"); os demais, no nome da branch.
        if (parts.Length == 2 && Regex.IsMatch(parts[1], $@"[/' ]{feature}-|\((?:passo )?{feature}\)"))
        {
            return CountCommits($"{parts[0]}^1..{parts[0]}^2");
        }
    }

    var branch = RunGit(root, "for-each-ref", "--format=%(refname:short)", $"refs/heads/{feature}-*", $"refs/remotes/origin/{feature}-*").Output
        .Split('\n', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

    return branch is null ? null : CountCommits($"{main}..{branch}");
}

int? CountCommits(string range)
{
    var result = RunGit(root, "rev-list", "--no-merges", "--count", range);

    return result.ExitCode == 0 && int.TryParse(result.Output.Trim(), CultureInfo.InvariantCulture, out var count) ? count : null;
}

// ---------- Apoio ----------
// Uma linha "| NNN | ... |" da tabela de métricas, dividida em células (a primeira é a feature).
static List<string>? RowCells(string line, out string? feature)
{
    feature = null;
    var match = Regex.Match(line, @"^\|\s*(\d{3})\s*\|");

    if (!match.Success)
    {
        return null;
    }

    feature = match.Groups[1].Value;

    return line.Trim().Trim('|').Split('|').Select(cell => cell.Trim()).ToList();
}

string DefaultTranscriptsFolder()
{
    var slug = Regex.Replace(root, "[^A-Za-z0-9]", "-");

    return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "projects", slug);
}

static (int ExitCode, string Output) RunGit(string directory, params string[] arguments)
{
    var startInfo = new ProcessStartInfo("git")
    {
        WorkingDirectory = directory,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
    };

    foreach (var argument in arguments)
    {
        startInfo.ArgumentList.Add(argument);
    }

    try
    {
        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();

        return (process.ExitCode, output);
    }
    catch (System.ComponentModel.Win32Exception)
    {
        return (127, string.Empty);
    }
}

sealed class Totals
{
    public long Input { get; set; }

    public long Output { get; set; }

    public long CacheCreated { get; set; }

    public long CacheRead { get; set; }

    public long AuxiliaryTokens { get; set; }

    public double AgentSeconds { get; set; }

    public double WaitSeconds { get; set; }

    public double IdleSeconds { get; set; }

    public int HumanMessages { get; set; }
}

sealed record TurnEvent(DateTimeOffset Moment, string Feature, bool Human);

sealed record Response(string Feature, bool Auxiliary, int Order, long Input, long Output, long CacheCreated, long CacheRead)
{
    public Response MaxWith(Response other) =>
        this with
        {
            Input = Math.Max(Input, other.Input),
            Output = Math.Max(Output, other.Output),
            CacheCreated = Math.Max(CacheCreated, other.CacheCreated),
            CacheRead = Math.Max(CacheRead, other.CacheRead),
        };
}
