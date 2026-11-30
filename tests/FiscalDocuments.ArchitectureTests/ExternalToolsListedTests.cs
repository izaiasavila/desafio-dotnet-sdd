using System.Text.RegularExpressions;

namespace FiscalDocuments.ArchitectureTests;

/// <summary>As imagens e as ferramentas fora dos pacotes aparecem em docs/dependencias.md, com versão fixa e licença (ADR 21).</summary>
public sealed partial class ExternalToolsListedTests
{
    [GeneratedRegex(@"^\s+image:\s*(\S+)", RegexOptions.Multiline)]
    private static partial Regex ComposeImage();

    [GeneratedRegex(@"IMAGEM_K6=(\S+)")]
    private static partial Regex LoadImage();

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FiscalDocuments.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada.");
    }

    private static IEnumerable<string> Images()
    {
        var root = Root();
        var compose = File.ReadAllText(Path.Combine(root, "docker-compose.yml"));
        var load = File.ReadAllText(Path.Combine(root, "tests", "load", "rodar.sh"));

        return ComposeImage().Matches(compose).Select(match => match.Groups[1].Value)
            .Concat(LoadImage().Matches(load).Select(match => match.Groups[1].Value))
            .Distinct();
    }

    [Test]
    [Property("Requisito", "005/FR-024")]
    public void Toda_imagem_do_compose_e_da_carga_tem_versao_fixa_e_esta_listada_com_a_licenca()
    {
        var document = File.ReadAllLines(Path.Combine(Root(), "docs", "dependencias.md"));

        foreach (var image in Images())
        {
            image.Should().NotEndWith(":latest").And.Contain(":", "a imagem precisa de tag fixa");

            var line = document.SingleOrDefault(text => text.TrimStart().StartsWith('-') && text.Contains($"`{image}`", StringComparison.Ordinal));

            line.Should().NotBeNull($"a imagem {image} precisa estar em docs/dependencias.md");
            line.Should().MatchRegex(@"(MIT|Apache-2\.0|MPL-2\.0|AGPL-3\.0|PostgreSQL)", $"a linha de {image} precisa dizer a licença");
        }
    }

    [Test]
    [Property("Requisito", "005/FR-024")]
    public void As_imagens_nao_entram_em_tabela_porque_o_teste_de_pacotes_leria_cada_linha_como_pacote()
    {
        var document = File.ReadAllLines(Path.Combine(Root(), "docs", "dependencias.md"));

        foreach (var image in Images())
        {
            document.Where(text => text.TrimStart().StartsWith('|')).Should().NotContain(text => text.Contains(image, StringComparison.Ordinal));
        }
    }

    [Test]
    [Property("Requisito", "005/FR-024")]
    public void A_licenca_do_k6_e_o_processo_separado_estao_escritos()
    {
        var text = File.ReadAllText(Path.Combine(Root(), "docs", "dependencias.md"));

        text.Should().Contain("AGPL-3.0");
        text.Should().Contain("processo separado");
    }
}
