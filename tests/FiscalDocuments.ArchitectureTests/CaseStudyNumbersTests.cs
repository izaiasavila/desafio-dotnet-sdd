using System.Text.RegularExpressions;

namespace FiscalDocuments.ArchitectureTests;

/// <summary>Todo número que a leitura do estudo de caso cita entre crases existe nas fontes (006/FR-018, SC-005).</summary>
public sealed partial class CaseStudyNumbersTests
{
    [GeneratedRegex(@"`(\d+(?:[.,]\d+)?)`")]
    private static partial Regex Quoted();

    [GeneratedRegex(@"\d+(?:,\d+)?")]
    private static partial Regex Number();

    private static string Folder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FiscalDocuments.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada."), "docs", "estudo-de-caso");
    }

    /// <summary>Os números das tabelas de métricas e as contagens de intervenções (linhas e linhas por tipo).</summary>
    internal static HashSet<string> Sources(string folder)
    {
        var numbers = new HashSet<string>(StringComparer.Ordinal);

        foreach (var name in new[] { "metricas.md", "metricas-medicao.md" })
        {
            foreach (Match match in Number().Matches(File.ReadAllText(Path.Combine(folder, name))))
            {
                numbers.Add(match.Value);
            }
        }

        var rows = File.ReadAllLines(Path.Combine(folder, "intervencoes.md"))
            .Where(line => Regex.IsMatch(line, @"^\|\s*\d+\s*\|"))
            .Select(line => line.Trim().Trim('|').Split('|').Select(cell => cell.Trim()).ToArray())
            .ToList();

        numbers.Add(rows.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));

        foreach (var group in rows.GroupBy(row => row[3], StringComparer.Ordinal))
        {
            numbers.Add(group.Count().ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        foreach (var group in rows.GroupBy(row => row[2], StringComparer.Ordinal))
        {
            numbers.Add(group.Count().ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        return numbers;
    }

    internal static IReadOnlyList<string> UnknownNumbers(string text, HashSet<string> sources) =>
        Quoted().Matches(text).Select(match => match.Groups[1].Value).Where(number => !sources.Contains(number.Replace('.', ','))).Distinct().ToList();

    [Test]
    [Property("Requisito", "006/FR-018")]
    [Property("Requisito", "006/SC-005")]
    public void Todo_numero_entre_crases_da_leitura_existe_nas_fontes()
    {
        var folder = Folder();
        var reading = File.ReadAllText(Path.Combine(folder, "leitura.md"));

        Quoted().Matches(reading).Should().NotBeEmpty("a leitura precisa citar números");
        UnknownNumbers(reading, Sources(folder)).Should().BeEmpty("cada número citado precisa existir em metricas.md, em metricas-medicao.md ou nas contagens de intervencoes.md");
    }

    [Test]
    [Property("Requisito", "006/FR-018")]
    public void O_teste_acha_um_numero_que_nao_existe_nas_fontes()
    {
        var sources = new HashSet<string> { "10", "25,3" };

        UnknownNumbers("tem `10` e `25.3` e também `4242`", sources).Should().Equal("4242");
    }

    [Test]
    [Property("Requisito", "006/FR-019")]
    public void A_leitura_diz_o_que_o_estudo_nao_consegue_concluir()
    {
        var reading = File.ReadAllText(Path.Combine(Folder(), "leitura.md"));

        reading.Should().Contain("## O que este estudo não consegue dizer");
        reading.Should().ContainEquivalentOf("uma máquina").And.ContainEquivalentOf("um agente").And.ContainEquivalentOf("uma pessoa");
    }

    [Test]
    [Property("Requisito", "006/FR-016")]
    [Property("Requisito", "006/FR-017")]
    [Property("Requisito", "006/SC-003")]
    public void A_tabela_de_metricas_nao_tem_a_medir_nem_a_contar_no_PR()
    {
        var table = File.ReadAllText(Path.Combine(Folder(), "metricas.md"));
        var rows = table.Split('\n').Where(line => Regex.IsMatch(line, @"^\|\s*00\d\s*\|")).ToList();

        rows.Should().HaveCountGreaterThanOrEqualTo(6);
        table.Should().NotContain("a medir").And.NotContain("a contar no PR");
    }
}
