using System.Diagnostics;
using System.Text;

namespace FiscalDocuments.UnitTests.Tools;

/// <summary>
/// A matriz requisito → prova gerada por <c>tools/rastreabilidade.cs --matriz</c>, contra repositórios de exemplo em pasta
/// temporária. Como no outro teste do script, o código de exemplo é montado em tempo de execução, para este arquivo não
/// virar evidência de requisitos inexistentes quando o script varrer o repositório de verdade.
/// </summary>
[TestFixture]
public sealed class TraceabilityMatrixTests
{
    private const string MatrixFile = "docs/matriz-requisitos.md";

    private string _root = string.Empty;

    [SetUp]
    public void CreateSampleRoot()
    {
        _root = Path.Combine(Path.GetTempPath(), "matriz-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_root);
        WriteSpec("001-fundacao", "FR-001", "FR-002", "FR-010");
        WriteTest("Um.cs", "001/FR-001", "Um", "PrimeiroCaso");
        WriteLoadScript("// " + "Requisito" + ": 001/FR-002 limite de exemplo");
        WriteVerifications("001-fundacao", "001/FR-010 | true");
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
    [Property("Requisito", "005/FR-022")]
    [Property("Requisito", "005/SC-005")]
    public async Task A_matriz_lista_o_teste_o_script_de_carga_e_a_verificacao_de_cada_requisito_em_ordem()
    {
        var result = await RunScriptAsync("--matriz");
        var matrix = await File.ReadAllTextAsync(Path.Combine(_root, MatrixFile));

        result.ExitCode.Should().Be(0, result.Output);
        matrix.Should().Contain("| 001/FR-001 | teste `Exemplo: Um.PrimeiroCaso` |");
        matrix.Should().Contain("| 001/FR-002 | carga `tests/load/carga.js` |");
        matrix.Should().Contain("| 001/FR-010 | verificação `specs/001-fundacao/verificacoes.txt` |");
        matrix.IndexOf("001/FR-001", StringComparison.Ordinal).Should().BeLessThan(matrix.IndexOf("001/FR-002", StringComparison.Ordinal));
        matrix.IndexOf("001/FR-002", StringComparison.Ordinal).Should().BeLessThan(matrix.IndexOf("001/FR-010", StringComparison.Ordinal));
        matrix.Should().Contain("Total: 3 requisitos, todos com pelo menos uma prova.");
    }

    [Test]
    [Property("Requisito", "005/FR-022")]
    public async Task A_matriz_gerada_duas_vezes_e_identica_e_nao_traz_data_nem_maquina()
    {
        await RunScriptAsync("--matriz");
        var first = await File.ReadAllBytesAsync(Path.Combine(_root, MatrixFile));
        await RunScriptAsync("--matriz");
        var second = await File.ReadAllBytesAsync(Path.Combine(_root, MatrixFile));
        var text = Encoding.UTF8.GetString(second);

        second.Should().Equal(first);
        text.Should().NotMatchRegex(@"\d{4}-\d{2}-\d{2}");
        text.Should().NotContain(Environment.MachineName);
        text.Should().NotContain(_root);
    }

    [Test]
    [Property("Requisito", "005/FR-023")]
    public async Task A_auditoria_passa_com_a_matriz_em_dia()
    {
        await RunScriptAsync("--matriz");

        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(0, result.Output);
        result.Output.Should().Contain("3 requisitos, 3 com evidência");
    }

    [Test]
    [Property("Requisito", "005/FR-023")]
    public async Task A_auditoria_falha_e_diz_o_comando_quando_a_matriz_nao_bate_com_o_codigo()
    {
        await RunScriptAsync("--matriz");
        WriteTest("Um.cs", "001/FR-001", "Um", "OutroNome");

        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(1, result.Output);
        result.Output.Should().Contain("docs/matriz-requisitos.md desatualizada");
        result.Output.Should().Contain("rastreabilidade.cs -- --matriz");
    }

    [Test]
    [Property("Requisito", "005/FR-023")]
    public async Task Sem_matriz_versionada_a_auditoria_segue_como_antes()
    {
        var result = await RunScriptAsync();

        result.ExitCode.Should().Be(0, result.Output);
        result.Output.Should().NotContain("matriz");
        File.Exists(Path.Combine(_root, MatrixFile)).Should().BeFalse();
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

    private void WriteTest(string fileName, string identifier, string className, string methodName)
    {
        var directory = Path.Combine(_root, "tests", "Exemplo");
        Directory.CreateDirectory(directory);
        var source = $"public class {className}\n{{\n    [Test]\n    [Property(\"Requisito\", \"{identifier}\")]\n    public void {methodName}() {{ }}\n}}\n";
        File.WriteAllText(Path.Combine(directory, fileName), source);
    }

    private void WriteLoadScript(string line)
    {
        var directory = Path.Combine(_root, "tests", "load");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "carga.js"), line + "\n");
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
