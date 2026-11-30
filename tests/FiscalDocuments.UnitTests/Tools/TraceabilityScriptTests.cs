using System.Diagnostics;
using System.Text;

namespace FiscalDocuments.UnitTests.Tools;

/// <summary>
/// Executa o script <c>tools/rastreabilidade.cs</c> contra repositórios de exemplo montados em pasta temporária.
/// Os trechos de exemplo são montados em tempo de execução para que este arquivo não vire evidência
/// de requisitos inexistentes quando o script varrer o repositório de verdade.
/// </summary>
[TestFixture]
public sealed class TraceabilityScriptTests
{
    private string _root = string.Empty;

    [SetUp]
    public void CreateSampleRoot()
    {
        _root = Path.Combine(Path.GetTempPath(), "rastreabilidade-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
    }

    [TearDown]
    public void DeleteSampleRoot()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Test]
    [Property("Requisito", "001/FR-020")]
    public async Task Requisito_com_teste_passa()
    {
        WriteSpec("001-fundacao", "FR-001", "FR-002");
        WriteTest("Um.cs", "001/FR-001");
        WriteTest("Dois.cs", "001/FR-002");

        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(0, result.Output);
        result.Output.Should().Contain("2 requisitos, 2 com evidência");
    }

    [Test]
    [Property("Requisito", "001/FR-020")]
    public async Task Requisito_sem_evidencia_falha_com_o_identificador_completo()
    {
        WriteSpec("001-fundacao", "FR-001", "FR-007");
        WriteTest("Um.cs", "001/FR-001");

        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("001/FR-007: sem evidência");
        result.Output.Should().Contain("2 requisitos, 1 com evidência");
    }

    [Test]
    [Property("Requisito", "001/FR-020")]
    public async Task Evidencia_de_requisito_inexistente_falha()
    {
        WriteSpec("001-fundacao", "FR-001");
        WriteTest("Um.cs", "001/FR-001");
        WriteTest("Fantasma.cs", "001/FR-099");

        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("001/FR-099: evidência sem requisito");
    }

    [Test]
    [Property("Requisito", "001/FR-020")]
    public async Task Identificador_sem_numero_de_feature_falha()
    {
        WriteSpec("001-fundacao", "FR-012");
        WriteTest("Um.cs", "FR-012");

        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("FR-012: identificador sem feature");
    }

    [Test]
    [Property("Requisito", "001/FR-020")]
    public async Task Marcador_no_script_de_carga_vale_como_evidencia()
    {
        WriteSpec("005-carga", "FR-003");
        Directory.CreateDirectory(Path.Combine(_root, "tests", "load"));
        File.WriteAllText(Path.Combine(_root, "tests", "load", "emissao.js"), "// Requisito: 005/FR-003\nexport default function () {}\n");

        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(0, result.Output);
        result.Output.Should().Contain("1 requisitos, 1 com evidência");
    }

    [Test]
    [Property("Requisito", "001/FR-020")]
    public async Task Verificacao_declarada_vale_como_evidencia_sem_ser_executada()
    {
        WriteSpec("001-fundacao", "FR-023");
        WriteVerifications("001-fundacao", "# comentário", "", "001/FR-023 | exit 1");

        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(0, result.Output);
        result.Output.Should().Contain("1 requisitos, 1 com evidência");
    }

    [Test]
    [Property("Requisito", "001/FR-020")]
    public async Task Verificacao_declarada_que_falha_quebra_ao_executar()
    {
        WriteSpec("001-fundacao", "FR-023");
        WriteVerifications("001-fundacao", "001/FR-023 | exit 1");

        var result = await RunScriptAsync("--executar-verificacoes");

        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("001/FR-023: verificação falhou (código 1)");
    }

    [Test]
    [Property("Requisito", "001/FR-020")]
    public async Task Verificacao_declarada_que_passa_nao_quebra_ao_executar()
    {
        WriteSpec("001-fundacao", "FR-023");
        WriteVerifications("001-fundacao", "001/FR-023 | exit 0");

        var result = await RunScriptAsync("--executar-verificacoes");

        result.ExitCode.Should().Be(0, result.Output);
        result.Output.Should().NotContain("verificação falhou");
    }

    private void WriteSpec(string feature, params string[] requirements)
    {
        var directory = Path.Combine(_root, "specs", feature);
        Directory.CreateDirectory(directory);
        var builder = new StringBuilder("# Especificação de exemplo\n\n");
        foreach (var requirement in requirements)
        {
            builder.Append("- **").Append(requirement).Append("**: O sistema DEVE fazer algo (origem: exemplo)\n");
        }

        File.WriteAllText(Path.Combine(directory, "spec.md"), builder.ToString());
    }

    private void WriteTest(string fileName, string identifier)
    {
        var directory = Path.Combine(_root, "tests", "Exemplo");
        Directory.CreateDirectory(directory);
        var source = $"public class Exemplo\n{{\n    [Test]\n    [Property(\"Requisito\", \"{identifier}\")]\n    public void Caso() {{ }}\n}}\n";
        File.WriteAllText(Path.Combine(directory, fileName), source);
    }

    private void WriteVerifications(string feature, params string[] lines) =>
        File.WriteAllLines(Path.Combine(_root, "specs", feature, "verificacoes.txt"), lines);

    private async Task<ScriptResult> RunScriptAsync(params string[] extraArguments)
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
        startInfo.ArgumentList.Add(Path.Combine(repositoryRoot, "tools", "rastreabilidade.cs"));
        startInfo.ArgumentList.Add("--");
        startInfo.ArgumentList.Add("--raiz");
        startInfo.ArgumentList.Add(_root);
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
