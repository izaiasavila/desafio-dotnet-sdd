using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace FiscalDocuments.ArchitectureTests;

/// <summary>
/// Política de dependências (ADR 21): versões fixas, licença aprovada e lista em docs/dependencias.md.
/// </summary>
[TestFixture]
public sealed partial class DependencyPolicyTests
{
    private static readonly string[] ApprovedLicenses = ["MIT", "Apache-2.0", "BSD-2-Clause", "BSD-3-Clause", "PostgreSQL"];

    private static readonly string[] SourceFolders = ["src", "tests"];

    private static readonly string[] AllowedRollForward = ["disable", "patch", "latestPatch"];

    [GeneratedRegex(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.\-]+)?$")]
    private static partial Regex ExactVersionPattern();

    [Test]
    [Property("Requisito", "001/FR-021")]
    public void Todo_pacote_do_Directory_Packages_props_tem_versao_exata()
    {
        var floating = ReadCentralPackages().Where(p => !IsExactVersion(p.Version)).Select(p => $"{p.Id} {p.Version}");

        floating.Should().BeEmpty("a versão de cada pacote precisa ser exata, sem intervalo nem curinga");
    }

    [Test]
    [Property("Requisito", "001/FR-021")]
    public void Todo_pacote_restaurado_tem_licenca_aprovada()
    {
        var declared = ReadDocumentedPackages();
        var rejected = new List<string>();

        foreach (var package in ReadRestoredPackages())
        {
            var license = ReadNuspecLicense(package.NuspecPath)
                ?? (declared.TryGetValue(package.Id, out var row) ? row.License : null);

            if (license is null)
            {
                rejected.Add($"{package.Id} {package.Version}: sem licença no nuspec nem em docs/dependencias.md");
            }
            else if (!IsApprovedLicense(license))
            {
                rejected.Add($"{package.Id} {package.Version}: licença {license} fora da lista aprovada");
            }
        }

        rejected.Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-021")]
    public void Global_json_fixa_o_SDK()
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(FindRepositoryRoot(), "global.json")));
        var sdk = document.RootElement.GetProperty("sdk");

        IsExactVersion(sdk.GetProperty("version").GetString()).Should().BeTrue("o SDK precisa ter versão exata");
        AllowedRollForward.Should().Contain(sdk.GetProperty("rollForward").GetString());
        sdk.GetProperty("allowPrerelease").GetBoolean().Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "001/FR-022")]
    public void Todo_pacote_da_solucao_aparece_em_dependencias_md()
    {
        var documented = ReadDocumentedPackages();
        var families = documented.Keys.Where(id => id.EndsWith(".*", StringComparison.Ordinal)).Select(id => id[..^1]).ToList();
        var missing = new List<string>();

        foreach (var package in ReadCentralPackages())
        {
            if (!documented.TryGetValue(package.Id, out var row))
            {
                missing.Add($"{package.Id}: não aparece em docs/dependencias.md");
            }
            else if (row.Version != package.Version)
            {
                missing.Add($"{package.Id}: docs/dependencias.md diz {row.Version}, Directory.Packages.props diz {package.Version}");
            }
        }

        foreach (var package in ReadRestoredPackages())
        {
            var covered = documented.ContainsKey(package.Id)
                || families.Any(prefix => package.Id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            if (!covered)
            {
                missing.Add($"{package.Id}: transitivo fora de docs/dependencias.md");
            }
        }

        missing.Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-022")]
    public void Dependencias_md_lista_as_ferramentas_externas_e_a_licenca_do_NetArchTest()
    {
        var text = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "docs", "dependencias.md"));

        text.Should().Contain("PostgreSQL").And.Contain("RabbitMQ").And.Contain("MPL-2.0");
        text.Should().Contain("k6").And.Contain("AGPL-3.0");
        var documented = ReadDocumentedPackages();
        documented.Should().ContainKey("NetArchTest.Rules");
        documented["NetArchTest.Rules"].License.Should().Be("MIT");
    }

    [Test]
    [Property("Requisito", "001/FR-021")]
    public void Controle_negativo_licenca_fora_da_lista_e_recusada()
    {
        var folder = Directory.CreateTempSubdirectory("nuspec-").FullName;
        try
        {
            var nuspec = Path.Combine(folder, "pacote.nuspec");
            File.WriteAllText(nuspec, NuspecWith("GPL-3.0-only"));

            var license = ReadNuspecLicense(nuspec);

            license.Should().Be("GPL-3.0-only");
            IsApprovedLicense(license!).Should().BeFalse();
            IsApprovedLicense("MIT").Should().BeTrue();
            IsApprovedLicense("Apache-2.0 OR MPL-2.0").Should().BeTrue("uma alternativa aprovada basta");
            IsApprovedLicense("GPL-3.0-only OR AGPL-3.0-only").Should().BeFalse();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Test]
    [Property("Requisito", "001/FR-021")]
    public void Controle_negativo_versao_flutuante_e_recusada()
    {
        IsExactVersion("1.3.2").Should().BeTrue();
        IsExactVersion("10.0.15").Should().BeTrue();
        IsExactVersion("1.*").Should().BeFalse();
        IsExactVersion("[1.0,2.0)").Should().BeFalse();
        IsExactVersion("1.0.0-*").Should().BeFalse();
        IsExactVersion(null).Should().BeFalse();
    }

    private static bool IsExactVersion(string? version) => version is not null && ExactVersionPattern().IsMatch(version);

    private static bool IsApprovedLicense(string expression) =>
        expression.Split(" OR ", StringSplitOptions.RemoveEmptyEntries)
            .Any(alternative => alternative.Split(" AND ", StringSplitOptions.RemoveEmptyEntries)
                .All(id => ApprovedLicenses.Contains(id.Trim('(', ')', ' '), StringComparer.OrdinalIgnoreCase)));

    private static string NuspecWith(string expression) =>
        $"<?xml version=\"1.0\"?><package xmlns=\"http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd\"><metadata><id>Exemplo</id><version>1.0.0</version><license type=\"expression\">{expression}</license></metadata></package>";

    private static string? ReadNuspecLicense(string nuspecPath)
    {
        if (!File.Exists(nuspecPath))
        {
            return null;
        }

        var license = XDocument.Load(nuspecPath).Descendants().FirstOrDefault(e => e.Name.LocalName == "license");
        return license?.Attribute("type")?.Value == "expression" ? license.Value.Trim() : null;
    }

    private static List<(string Id, string? Version)> ReadCentralPackages()
    {
        var props = XDocument.Load(Path.Combine(FindRepositoryRoot(), "Directory.Packages.props"));
        return props.Descendants()
            .Where(e => e.Name.LocalName == "PackageVersion")
            .Select(e => (e.Attribute("Include")!.Value, e.Attribute("Version")?.Value))
            .ToList();
    }

    private static Dictionary<string, (string Version, string License)> ReadDocumentedPackages()
    {
        var rows = new Dictionary<string, (string Version, string License)>(StringComparer.OrdinalIgnoreCase);
        var path = Path.Combine(FindRepositoryRoot(), "docs", "dependencias.md");
        File.Exists(path).Should().BeTrue("docs/dependencias.md precisa existir");

        foreach (var line in File.ReadLines(path).Where(l => l.TrimStart().StartsWith('|')))
        {
            var cells = line.Trim().Trim('|').Split('|').Select(c => c.Trim().Trim('`')).ToArray();
            if (cells.Length >= 3 && !cells[0].StartsWith("---", StringComparison.Ordinal) && cells[0] != "Pacote")
            {
                rows[cells[0]] = (cells[1], cells[2]);
            }
        }

        return rows;
    }

    private static List<(string Id, string Version, string NuspecPath)> ReadRestoredPackages()
    {
        var root = FindRepositoryRoot();
        var assetFiles = SourceFolders
            .SelectMany(folder => Directory.GetFiles(Path.Combine(root, folder), "project.assets.json", SearchOption.AllDirectories))
            .Where(file => Path.GetFileName(Path.GetDirectoryName(file)) == "obj")
            .ToList();
        assetFiles.Should().NotBeEmpty("o restore precisa ter rodado antes dos testes");

        var packages = new Dictionary<string, (string Id, string Version, string NuspecPath)>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in assetFiles)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            var folder = document.RootElement.GetProperty("packageFolders").EnumerateObject().First().Name;
            foreach (var library in document.RootElement.GetProperty("libraries").EnumerateObject())
            {
                if (library.Value.GetProperty("type").GetString() != "package")
                {
                    continue;
                }

                var parts = library.Name.Split('/');
                var lower = parts[0].ToLowerInvariant();
                packages[library.Name] = (parts[0], parts[1], Path.Combine(folder, lower, parts[1], lower + ".nuspec"));
            }
        }

        return [.. packages.Values.OrderBy(p => p.Id, StringComparer.OrdinalIgnoreCase)];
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
}
