using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace FiscalDocuments.UnitTests.Tools;

/// <summary>
/// Executa <c>tools/metricas.cs</c> contra transcrições de exemplo montadas em pasta temporária, com valores conhecidos.
/// O texto de exemplo é montado em tempo de execução para este arquivo não virar evidência de requisitos que não existem.
/// </summary>
[TestFixture]
public sealed class MetricsScriptTests
{
    private const string Canary = "CANARIO";
    private static readonly DateTimeOffset Start = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private string _root = string.Empty;
    private string _repository = string.Empty;
    private string _transcripts = string.Empty;

    [SetUp]
    public void CreateSampleFolders()
    {
        _root = Path.Combine(Path.GetTempPath(), "metricas-" + Guid.NewGuid().ToString("N"));
        _repository = Path.Combine(_root, "repositorio");
        _transcripts = Path.Combine(_root, "transcricoes");
        Directory.CreateDirectory(Path.Combine(_repository, "docs", "estudo-de-caso"));
        Directory.CreateDirectory(_transcripts);
        File.WriteAllText(Path.Combine(_repository, "docs", "estudo-de-caso", "metricas.md"), SampleTable());
    }

    [TearDown]
    public void DeleteSampleFolders()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Test]
    [Property("Requisito", "006/FR-009")]
    [Property("Requisito", "006/FR-012")]
    [Property("Requisito", "006/FR-013")]
    [Property("Requisito", "006/SC-003")]
    public async Task Soma_por_feature_os_tokens_contando_a_resposta_repetida_uma_vez_e_separando_os_auxiliares()
    {
        WriteStandardSession();

        var result = await RunAsync("--atualizar");
        var measurement = ReadMeasurement();

        result.ExitCode.Should().Be(0, result.Output);
        Row(measurement, "001").Should().Be("| 001 | 17 | 29 | 102 | 1052 | 100 | 1300 | 5,0 | 5,0 | 0,0 | 1 |");
        Row(measurement, "002").Should().Be("| 002 | 1 | 2 | 3 | 4 | 0 | 10 | 1,0 | 0,0 | 49,0 | 1 |");
        Row(measurement, "fora de feature").Should().Be("| fora de feature | 100 | 100 | 100 | 100 | 0 | 400 | 1,0 | 0,0 | 0,0 | 1 |");
    }

    [Test]
    [Property("Requisito", "006/FR-016")]
    [Property("Requisito", "006/SC-003")]
    public async Task Feature_sem_mensagem_sai_como_sem_transcricao_e_nunca_como_zero()
    {
        WriteStandardSession();

        await RunAsync("--atualizar");
        var measurement = ReadMeasurement();

        Row(measurement, "003").Should().Be("| 003 | sem transcrição | sem transcrição | sem transcrição | sem transcrição | sem transcrição | sem transcrição | sem transcrição | sem transcrição | sem transcrição | sem transcrição |");
        TableRow(ReadCaseStudyTable(), "003").Should().Contain("sem transcrição").And.NotContain(" 0,0 ");
    }

    [Test]
    [Property("Requisito", "006/FR-010")]
    public async Task O_limite_de_ociosidade_pode_ser_trocado_e_as_definicoes_ficam_junto_do_resultado()
    {
        WriteStandardSession();

        await RunAsync("--atualizar", "--ociosidade", "60");
        var measurement = ReadMeasurement();

        Row(measurement, "002").Should().Be("| 002 | 1 | 2 | 3 | 4 | 0 | 10 | 1,0 | 49,0 | 0,0 | 1 |");
        measurement.Should().Contain("## Definições").And.Contain("60 minutos").And.Contain("espera humana").And.Contain("tempo do agente");
    }

    [Test]
    [Property("Requisito", "006/FR-016")]
    public async Task Atualizar_completa_so_as_tres_colunas_e_uma_segunda_execucao_nao_muda_nada()
    {
        WriteStandardSession();

        await RunAsync("--atualizar");
        var first = ReadCaseStudyTable();
        await RunAsync("--atualizar");
        var second = ReadCaseStudyTable();

        second.Should().Be(first);
        var row = TableRow(first, "001").Split('|').Select(cell => cell.Trim()).ToArray();
        row[2].Should().Be("22");
        row[3].Should().Be("1");
        row[4].Should().Be("119");
        row[9].Should().Be("0,0 M de entrada e saída; 0,0 M com cache");
        row[10].Should().Be("5,0 min");
        row[11].Should().Be("5,0 min");
        TableRow(first, "004").Should().Contain("a medir").And.NotContain("sem transcrição min");
    }

    [Test]
    [Property("Requisito", "006/FR-011")]
    public async Task A_mesma_pasta_de_transcricoes_da_o_mesmo_resultado_byte_a_byte_sem_data_nem_maquina()
    {
        WriteStandardSession();

        await RunAsync("--atualizar");
        var first = File.ReadAllBytes(MeasurementPath());
        await RunAsync("--atualizar");
        var second = File.ReadAllBytes(MeasurementPath());
        var text = Encoding.UTF8.GetString(second);

        second.Should().Equal(first);
        text.Should().NotMatchRegex(@"\d{4}-\d{2}-\d{2}");
        text.Should().NotContain(Environment.MachineName);
        text.Should().NotContain(_root);
    }

    [Test]
    [Property("Requisito", "006/FR-014")]
    [Property("Requisito", "006/SC-004")]
    public async Task Nada_do_que_nao_e_estrutura_aparece_no_arquivo_na_tela_nem_no_erro()
    {
        WriteStandardSession();
        File.AppendAllText(Path.Combine(_transcripts, "sessao-1.jsonl"), "{\"type\":\"user\",\"x\":\"" + Canary + "-LINHA-ILEGIVEL\n");

        var result = await RunAsync("--atualizar");

        result.ExitCode.Should().Be(0, result.Output);
        result.Output.Should().NotContain(Canary);
        ReadMeasurement().Should().NotContain(Canary);
        ReadCaseStudyTable().Should().NotContain(Canary);

        foreach (var file in Directory.GetFiles(Path.Combine(_repository, "docs", "estudo-de-caso")))
        {
            File.ReadAllText(file).Should().NotContain(Canary, file);
        }

        ReadMeasurement().Should().Contain("Linhas ilegíveis ignoradas: 1");
    }

    [Test]
    [Property("Requisito", "006/FR-015")]
    public async Task A_pasta_de_transcricoes_dentro_do_repositorio_e_recusada_sem_ler_nada()
    {
        var inside = Path.Combine(_repository, "transcricoes");
        Directory.CreateDirectory(inside);
        File.WriteAllText(Path.Combine(inside, "sessao-1.jsonl"), Line("user", "001-fundacao", 0, human: true) + "\n");

        var result = await RunAsync(["--atualizar"], folder: inside);

        result.ExitCode.Should().Be(2, result.Output);
        result.Output.Should().Contain("dentro do repositório");
        File.Exists(MeasurementPath()).Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "006/FR-015")]
    public async Task Sem_transcricao_o_script_sai_com_2_e_nao_altera_arquivo()
    {
        var before = ReadCaseStudyTable();

        var result = await RunAsync("--atualizar");

        result.ExitCode.Should().Be(2, result.Output);
        result.Output.Should().ContainEquivalentOf("nenhuma transcrição");
        ReadCaseStudyTable().Should().Be(before);
        File.Exists(MeasurementPath()).Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "006/FR-017")]
    public async Task Commits_conta_os_commits_da_branch_pelo_git_sem_o_merge()
    {
        InitializeGitRepository();

        var result = await RunAsync("--commits");
        var table = ReadCaseStudyTable();

        result.ExitCode.Should().Be(0, result.Output);
        TableRow(table, "001").Split('|')[2].Trim().Should().Be("2");
        TableRow(table, "002").Split('|')[2].Trim().Should().Be("3");
        TableRow(table, "003").Split('|')[2].Trim().Should().Be("1");
    }

    private static string SampleTable() =>
        "# Métricas por feature\n\n" +
        "| Feature | Commits | PRs | Testes novos | Tarefas do converge | Falhas pegas na validação | ADRs novos ou alterados | Intervenções | Tokens | Tempo do agente | Espera humana |\n" +
        "|---|---|---|---|---|---|---|---|---|---|---|\n" +
        "| 001 | 22 | 1 | 119 | 3 | 5 | 1 | 9 | a medir | a medir | a medir |\n" +
        "| 002 | 18 | 1 | 218 | 2 | 3 | 3 | 5 | a medir | a medir | a medir |\n" +
        "| 003 | a contar no PR | 1 | 137 | 1 | 3 | 1 | 2 | a medir | a medir | a medir |\n" +
        "| 004 | a contar no PR | 1 | 175 | a medir | 6 | 3 | 4 | a medir | a medir | a medir |\n\n" +
        "Definições:\n\n- Commits: commits da branch da feature, sem o merge.\n";

    private string MeasurementPath() => Path.Combine(_repository, "docs", "estudo-de-caso", "metricas-medicao.md");

    private string ReadMeasurement() => File.ReadAllText(MeasurementPath());

    private string ReadCaseStudyTable() => File.ReadAllText(Path.Combine(_repository, "docs", "estudo-de-caso", "metricas.md"));

    private static string Row(string measurement, string feature) =>
        measurement.Split('\n').Single(line => line.StartsWith($"| {feature} |", StringComparison.Ordinal));

    private static string TableRow(string table, string feature) =>
        table.Split('\n').Single(line => line.StartsWith($"| {feature} |", StringComparison.Ordinal));

    private static string Line(
        string type,
        string? branch,
        double minutes,
        bool human = false,
        bool toolResult = false,
        bool compactSummary = false,
        string? messageId = null,
        (int Input, int Output, int CacheCreated, int CacheRead)? usage = null,
        bool sidechain = false)
    {
        var entry = new Dictionary<string, object?>
        {
            ["type"] = type,
            ["timestamp"] = Start.AddMinutes(minutes).ToString("O", System.Globalization.CultureInfo.InvariantCulture),
            ["isSidechain"] = sidechain,
            ["cwd"] = "/Users/" + Canary.ToLowerInvariant() + "-usuario/segredo",
            ["sessionId"] = Canary + "-SESSAO",
            ["slug"] = Canary + "-SLUG",
        };

        if (branch is not null)
        {
            entry["gitBranch"] = branch;
        }

        if (toolResult)
        {
            entry["toolUseResult"] = new { texto = Canary + "-FERRAMENTA" };
        }

        if (compactSummary)
        {
            entry["isCompactSummary"] = true;
        }

        var message = new Dictionary<string, object?> { ["content"] = Canary + "-TEXTO " + (human ? "humano" : "agente") };

        if (messageId is not null)
        {
            message["id"] = messageId;
        }

        if (usage is { } value)
        {
            message["usage"] = new Dictionary<string, int>
            {
                ["input_tokens"] = value.Input,
                ["output_tokens"] = value.Output,
                ["cache_creation_input_tokens"] = value.CacheCreated,
                ["cache_read_input_tokens"] = value.CacheRead,
            };
        }

        entry["message"] = message;

        return JsonSerializer.Serialize(entry);
    }

    private void WriteStandardSession()
    {
        var m1 = (10, 20, 100, 1000);
        var lines = new List<string>
        {
            Line("user", "001-fundacao", 0, human: true),
            Line("assistant", "001-fundacao", 1, messageId: "m1", usage: m1),
            Line("assistant", "001-fundacao", 2, messageId: "m1", usage: m1),
            Line("user", "001-fundacao", 3, toolResult: true),
            Line("assistant", "001-fundacao", 4, messageId: "m2", usage: (5, 7, 0, 50)),
            Line("assistant", null, 5, messageId: "m6", usage: (2, 2, 2, 2)),
            Line("user", "002-ingestao", 10, human: true),
            Line("assistant", "002-ingestao", 11, messageId: "m3", usage: (1, 2, 3, 4)),
            Line("user", "main", 60, human: true),
            Line("assistant", "main", 61, messageId: "m4", usage: (100, 100, 100, 100)),
            Line("user", "001-fundacao", 62, compactSummary: true),
        };

        File.WriteAllText(Path.Combine(_transcripts, "sessao-1.jsonl"), string.Join('\n', lines) + "\n");
        Directory.CreateDirectory(Path.Combine(_transcripts, "sessao-1", "subagents"));
        File.WriteAllText(
            Path.Combine(_transcripts, "sessao-1", "subagents", "agente-1.jsonl"),
            Line("assistant", "001-fundacao", 3, messageId: "m5", usage: (50, 50, 0, 0), sidechain: true) + "\n");
    }

    private void InitializeGitRepository()
    {
        Git("init", "-q", "-b", "main");
        Git("config", "user.email", "teste@users.noreply.github.com");
        Git("config", "user.name", "Teste");
        Git("config", "commit.gpgsign", "false");
        Git("commit", "-q", "--allow-empty", "-m", "inicio");

        foreach (var (branch, count, pull) in new[] { ("001-fundacao", 2, 1), ("002-ingestao", 3, 2) })
        {
            Git("switch", "-q", "-c", branch, "main");

            for (var index = 1; index <= count; index++)
            {
                Git("commit", "-q", "--allow-empty", "-m", $"trabalho {index} de {branch}");
            }

            Git("switch", "-q", "main");
            Git("merge", "-q", "--no-ff", "-m", $"Merge pull request #{pull} from usuario/{branch}", branch);
        }

        Git("switch", "-q", "-c", "003-gerenciamento", "main");
        Git("commit", "-q", "--allow-empty", "-m", "trabalho em andamento");
        Git("switch", "-q", "main");
    }

    private void Git(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("git") { WorkingDirectory = _repository, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)!;
        process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        process.ExitCode.Should().Be(0, $"git {string.Join(' ', arguments)}: {error}");
    }

    private Task<ScriptResult> RunAsync(params string[] extraArguments) => RunAsync(extraArguments, _transcripts);

    private async Task<ScriptResult> RunAsync(string[] extraArguments, string folder)
    {
        var repositoryRoot = FindRepositoryRoot();
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = repositoryRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add(Path.Combine(repositoryRoot, "tools", "metricas.cs"));
        startInfo.ArgumentList.Add("--");
        startInfo.ArgumentList.Add("--raiz");
        startInfo.ArgumentList.Add(_repository);
        startInfo.ArgumentList.Add("--transcricoes");
        startInfo.ArgumentList.Add(folder);

        foreach (var argument in extraArguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = Process.Start(startInfo)!;
        var standardOutput = process.StandardOutput.ReadToEndAsync();
        var standardError = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        await process.WaitForExitAsync(timeout.Token);

        return new ScriptResult(process.ExitCode, await standardOutput + await standardError);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "global.json")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("global.json não encontrado acima de " + AppContext.BaseDirectory);
    }

    private sealed record ScriptResult(int ExitCode, string Output);
}
