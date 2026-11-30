using System.Diagnostics;
using System.Text.RegularExpressions;

namespace FiscalDocuments.ArchitectureTests;

/// <summary>O repositório público não traz caminho da máquina de quem desenvolveu nem endereço de e-mail pessoal (006/FR-008).</summary>
public sealed partial class PublicRepositoryTests
{
    private static readonly string[] AllowedEmails = ["noreply@anthropic.com"];

    [GeneratedRegex(@"/Users/[A-Za-z0-9._-]+|/home/[A-Za-z0-9._-]+|[A-Za-z]:\\Users\\")]
    private static partial Regex MachinePath();

    // "usuário:senha@host" de uma URI não é um endereço de e-mail: o que vem antes do arroba não pode começar depois de ":" ou "/".
    [GeneratedRegex(@"(?<![A-Za-z0-9._%+:/-])[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex Email();

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FiscalDocuments.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada.");
    }

    private static IEnumerable<string> TrackedTextFiles(string root)
    {
        var startInfo = new ProcessStartInfo("git") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        startInfo.ArgumentList.Add("ls-files");
        startInfo.ArgumentList.Add("-z");
        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();

        foreach (var name in output.Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            var path = Path.Combine(root, name);

            if (File.Exists(path) && IsText(path))
            {
                yield return path;
            }
        }
    }

    private static bool IsText(string path)
    {
        using var stream = File.OpenRead(path);
        var buffer = new byte[Math.Min(4096, stream.Length)];
        _ = stream.Read(buffer, 0, buffer.Length);

        return !buffer.Contains((byte)0);
    }

    /// <summary>Onde há um caminho de máquina ou um e-mail que não seja dos permitidos; só arquivo e linha, nunca o texto achado.</summary>
    internal static IReadOnlyList<string> Findings(string path, string root)
    {
        var found = new List<string>();
        var lines = File.ReadAllLines(path);
        var name = Path.GetRelativePath(root, path).Replace('\\', '/');

        for (var index = 0; index < lines.Length; index++)
        {
            if (MachinePath().IsMatch(lines[index]))
            {
                found.Add($"{name}:{index + 1}: caminho da máquina de quem desenvolveu");
            }

            if (Email().Matches(lines[index]).Any(match => !IsAllowed(match.Value)))
            {
                found.Add($"{name}:{index + 1}: endereço de e-mail");
            }
        }

        return found;
    }

    // "git@host" é a sintaxe de remoto SSH, e não um endereço de pessoa.
    private static bool IsAllowed(string email) =>
        AllowedEmails.Contains(email, StringComparer.OrdinalIgnoreCase)
        || email.EndsWith("@users.noreply.github.com", StringComparison.OrdinalIgnoreCase)
        || email.StartsWith("git@", StringComparison.OrdinalIgnoreCase);

    [Test]
    [Property("Requisito", "006/FR-008")]
    [Property("Requisito", "006/SC-006")]
    public void Nenhum_arquivo_versionado_traz_caminho_de_maquina_nem_email_pessoal()
    {
        var root = Root();

        var findings = TrackedTextFiles(root).SelectMany(file => Findings(file, root)).ToList();

        findings.Should().BeEmpty(string.Join("; ", findings));
    }

    [Test]
    [Property("Requisito", "006/FR-008")]
    public void A_varredura_acha_o_caminho_e_o_email_e_aceita_so_os_permitidos_sem_repetir_o_texto()
    {
        var folder = Path.Combine(Path.GetTempPath(), "varredura-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);

        try
        {
            var file = Path.Combine(folder, "exemplo.md");
            File.WriteAllLines(file,
            [
                "limpo, com noreply@anthropic.com e 123+nome@users.noreply.github.com",
                "caminho /" + "Users/alguem/projeto e remoto git@github.com:org/repo.git",
                "e-mail pessoa" + "@exemplo.com.br",
                "e C:" + @"\Users\alguem",
            ]);

            var findings = Findings(file, folder);

            findings.Should().HaveCount(3);
            findings.Should().OnlyContain(finding => !finding.Contains("alguem", StringComparison.Ordinal) && !finding.Contains("exemplo.com", StringComparison.Ordinal));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
