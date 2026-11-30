using System.Text.RegularExpressions;

namespace FiscalDocuments.ArchitectureTests;

/// <summary>Todo link relativo do README e do estudo de caso leva a um arquivo e a um título que existem.</summary>
public sealed partial class DocumentationLinksTests
{
    [GeneratedRegex(@"\]\(([^)\s]+)\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"^(#{1,6})\s+(.+?)\s*#*\s*$")]
    private static partial Regex Heading();

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FiscalDocuments.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada.");
    }

    /// <summary>A âncora que o GitHub gera para um título: minúsculas, espaço vira hífen, o que não é letra, dígito ou hífen sai.</summary>
    internal static string Anchor(string heading)
    {
        var text = Regex.Replace(heading.Replace("`", string.Empty, StringComparison.Ordinal), @"\[([^\]]*)\]\([^)]*\)", "$1").ToLowerInvariant();
        var builder = new System.Text.StringBuilder();

        foreach (var character in text)
        {
            if (char.IsLetterOrDigit(character) || character == '-' || character == '_')
            {
                builder.Append(character);
            }
            else if (character == ' ')
            {
                builder.Append('-');
            }
        }

        return builder.ToString();
    }

    private static HashSet<string> Anchors(string file)
    {
        var anchors = new HashSet<string>(StringComparer.Ordinal);
        var inFence = false;

        foreach (var line in File.ReadLines(file))
        {
            if (line.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;

                continue;
            }

            var match = inFence ? Match.Empty : Heading().Match(line);

            if (match.Success)
            {
                anchors.Add(Anchor(match.Groups[2].Value));
            }
        }

        return anchors;
    }

    /// <summary>Os links relativos quebrados de um arquivo, cada um com a linha.</summary>
    internal static IReadOnlyList<string> BrokenLinks(string file, string root)
    {
        var broken = new List<string>();
        var lines = File.ReadAllLines(file);
        var relativeName = Path.GetRelativePath(root, file).Replace('\\', '/');
        var inFence = false;

        for (var index = 0; index < lines.Length; index++)
        {
            if (lines[index].TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                inFence = !inFence;

                continue;
            }

            if (inFence)
            {
                continue;
            }

            foreach (Match match in Link().Matches(lines[index]))
            {
                var target = match.Groups[1].Value;

                if (target.StartsWith("http", StringComparison.OrdinalIgnoreCase) || target.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var hash = target.IndexOf('#', StringComparison.Ordinal);
                var path = hash >= 0 ? target[..hash] : target;
                var anchor = hash >= 0 ? target[(hash + 1)..] : null;
                var destination = path.Length == 0 ? file : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, Uri.UnescapeDataString(path)));

                if (!File.Exists(destination) && !Directory.Exists(destination))
                {
                    broken.Add($"{relativeName}:{index + 1}: o arquivo do link não existe");
                }
                else if (anchor is { Length: > 0 } && File.Exists(destination) && destination.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !Anchors(destination).Contains(anchor))
                {
                    broken.Add($"{relativeName}:{index + 1}: o título do link não existe");
                }
            }
        }

        return broken;
    }

    [Test]
    [Property("Requisito", "006/FR-005")]
    [Property("Requisito", "006/SC-002")]
    public void Todo_link_relativo_do_README_e_do_estudo_de_caso_leva_a_arquivo_e_titulo_que_existem()
    {
        var root = Root();
        var files = new[] { Path.Combine(root, "README.md") }
            .Concat(Directory.GetFiles(Path.Combine(root, "docs", "estudo-de-caso"), "*.md"));

        files.SelectMany(file => BrokenLinks(file, root)).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "006/FR-005")]
    public void O_teste_acha_o_link_quebrado_e_a_ancora_quebrada_e_ignora_links_externos()
    {
        var folder = Path.Combine(Path.GetTempPath(), "links-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        try
        {
            File.WriteAllText(Path.Combine(folder, "existe.md"), "# Título de exemplo\n\n## Outra seção `com código`\n");
            var file = Path.Combine(folder, "origem.md");
            File.WriteAllLines(file,
            [
                "[ok](existe.md) [ok com âncora](existe.md#título-de-exemplo) [ok com código](existe.md#outra-seção-com-código)",
                "[arquivo ausente](ausente.md) [âncora ausente](existe.md#nao-existe) [externo](https://exemplo.invalido/x) [email](mailto:a@b.c)",
                "[interna ausente](#nao-existe-aqui)",
            ]);

            BrokenLinks(file, folder).Should().BeEquivalentTo(
                "origem.md:2: o arquivo do link não existe",
                "origem.md:2: o título do link não existe",
                "origem.md:3: o título do link não existe");
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
