using System.Text.RegularExpressions;

namespace FiscalDocuments.ArchitectureTests;

/// <summary>A lista de melhorias do README e o status das etapas batem com o ROADMAP, que é o dono (006/FR-006, FR-007).</summary>
public sealed partial class RoadmapAlignmentTests
{
    [GeneratedRegex(@"^\|\s*(\d{3}-[a-z-]+)\s*\|.*\|\s*([^|]+?)\s*\|\s*$", RegexOptions.Multiline)]
    private static partial Regex StageRow();

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FiscalDocuments.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada.");
    }

    private static string Section(string text, string heading)
    {
        var start = text.IndexOf(heading, StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"a seção {heading} precisa existir");
        var end = text.IndexOf("\n## ", start + heading.Length, StringComparison.Ordinal);

        return end < 0 ? text[start..] : text[start..end];
    }

    private static List<(string Item, string Adr)> OutOfScope(string roadmap)
    {
        var section = Section(roadmap, "## Fora do escopo");
        var rows = new List<(string, string)>();

        foreach (var line in section.Split('\n').Where(line => line.StartsWith('|')).Skip(2))
        {
            var cells = line.Trim().Trim('|').Split('|').Select(cell => cell.Trim()).ToArray();

            if (cells.Length == 2)
            {
                rows.Add((cells[0], cells[1]));
            }
        }

        return rows;
    }

    [Test]
    [Property("Requisito", "006/FR-007")]
    [Property("Requisito", "006/SC-007")]
    public void Cada_item_de_fora_do_escopo_do_ROADMAP_esta_nas_melhorias_do_README_com_o_adr()
    {
        var root = Root();
        var items = OutOfScope(File.ReadAllText(Path.Combine(root, "ROADMAP.md")));
        var improvements = Section(File.ReadAllText(Path.Combine(root, "README.md")), "## Possíveis melhorias com mais tempo");

        items.Should().NotBeEmpty();

        foreach (var (item, adr) in items)
        {
            improvements.Should().Contain(item, "o item do ROADMAP precisa estar nas melhorias do README");

            if (adr.Length > 0)
            {
                improvements.Should().MatchRegex($@"ADR {adr}\b", $"o item '{item}' precisa citar o ADR {adr}");
            }
        }
    }

    [Test]
    [Property("Requisito", "006/FR-006")]
    public void As_etapas_001_a_006_estao_feitas_no_ROADMAP_e_no_README()
    {
        var root = Root();
        var roadmap = File.ReadAllText(Path.Combine(root, "ROADMAP.md"));
        var readme = File.ReadAllText(Path.Combine(root, "README.md"));

        foreach (var stage in new[] { "001", "002", "003", "004", "005", "006" })
        {
            var roadmapRow = roadmap.Split('\n').FirstOrDefault(line => line.StartsWith($"| {stage}-", StringComparison.Ordinal));
            var readmeRow = readme.Split('\n').FirstOrDefault(line => line.StartsWith($"| {stage} ", StringComparison.Ordinal));

            roadmapRow.Should().NotBeNull($"a etapa {stage} precisa estar no ROADMAP");
            roadmapRow.Should().Contain("feito", $"a etapa {stage} do ROADMAP");
            readmeRow.Should().NotBeNull($"a etapa {stage} precisa estar no README");
            readmeRow.Should().EndWith("| feito |", $"a etapa {stage} do README");
        }
    }
}
