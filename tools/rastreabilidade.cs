// Confere se todo requisito funcional (FR) das specs tem evidência.
// Uso: dotnet run tools/rastreabilidade.cs -- [--raiz <pasta>] [--executar-verificacoes] [--matriz]
// Contrato: specs/001-fundacao/contracts/rastreabilidade.md e specs/005-qualidade-e-performance/contracts/matriz.md

using System.Diagnostics;
using System.Text.RegularExpressions;

var root = Directory.GetCurrentDirectory();
var runVerifications = false;
var writeMatrix = false;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--raiz" when i + 1 < args.Length:
            root = Path.GetFullPath(args[++i]);
            break;
        case "--executar-verificacoes":
            runVerifications = true;
            break;
        case "--matriz":
            writeMatrix = true;
            break;
        default:
            Console.Error.WriteLine($"Argumento desconhecido: {args[i]}");
            return 2;
    }
}

var problems = new List<string>();
var requirements = new SortedSet<string>(StringComparer.Ordinal);
var evidence = new Dictionary<string, List<string>>(StringComparer.Ordinal);
var proofs = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
var verifications = new List<(string Id, string Command)>();

var requirementLine = new Regex(@"^\s*-\s*\*\*(FR-\d{3})\*\*:", RegexOptions.Multiline);
var testMarker = new Regex(@"Property\(\s*""Requisito""\s*,\s*""([^""]+)""\s*\)");
var loadMarker = new Regex(@"Requisito:\s*([A-Za-z0-9/\-]+)");
var fullId = new Regex(@"^\d{3}/FR-\d{3}$");
var successCriterionId = new Regex(@"^\d{3}/SC-\d{3}$");
var methodDeclaration = new Regex(@"\b(?:public|private|internal|protected)\s+(?:static\s+)?(?:async\s+)?[\w.]+(?:<[^>()]*>)?(?:\[\])?\s+(\w+)\s*\(");
var typeDeclaration = new Regex(@"\b(?:class|record)\s+(\w+)");

var specsFolder = Path.Combine(root, "specs");
if (Directory.Exists(specsFolder))
{
    foreach (var featureFolder in Directory.GetDirectories(specsFolder).Order(StringComparer.Ordinal))
    {
        var featureNumber = Regex.Match(Path.GetFileName(featureFolder), @"^(\d{3})-").Groups[1].Value;
        var specFile = Path.Combine(featureFolder, "spec.md");
        if (featureNumber.Length == 0 || !File.Exists(specFile))
        {
            continue;
        }

        foreach (Match match in requirementLine.Matches(File.ReadAllText(specFile)))
        {
            requirements.Add($"{featureNumber}/{match.Groups[1].Value}");
        }

        var verificationFile = Path.Combine(featureFolder, "verificacoes.txt");
        if (File.Exists(verificationFile))
        {
            foreach (var line in File.ReadLines(verificationFile))
            {
                var text = line.Trim();
                if (text.Length == 0 || text.StartsWith('#'))
                {
                    continue;
                }

                var separator = text.IndexOf(" | ", StringComparison.Ordinal);
                if (separator < 0)
                {
                    problems.Add($"{Path.GetFileName(featureFolder)}/verificacoes.txt: linha sem ' | ': {text}");
                    continue;
                }

                var id = text[..separator].Trim();
                verifications.Add((id, text[(separator + 3)..].Trim()));
                AddEvidence(id, "verificação", $"verificação `{Relative(verificationFile)}`");
            }
        }
    }
}

var testsFolder = Path.Combine(root, "tests");
if (Directory.Exists(testsFolder))
{
    foreach (var file in Directory.EnumerateFiles(testsFolder, "*.cs", SearchOption.AllDirectories))
    {
        if (IsBuildOutput(file))
        {
            continue;
        }

        var source = File.ReadAllText(file);

        foreach (Match match in testMarker.Matches(source))
        {
            AddEvidence(match.Groups[1].Value, "teste", $"teste `{ProjectOf(file)}: {Path.GetFileNameWithoutExtension(file)}.{TestNameAfter(source, match.Index)}`");
        }
    }

    var loadFolder = Path.Combine(testsFolder, "load");
    if (Directory.Exists(loadFolder))
    {
        foreach (var file in Directory.EnumerateFiles(loadFolder, "*.js"))
        {
            foreach (Match match in loadMarker.Matches(File.ReadAllText(file)))
            {
                AddEvidence(match.Groups[1].Value, "carga", $"carga `{Relative(file)}`");
            }
        }
    }
}

foreach (var id in evidence.Keys.Order(StringComparer.Ordinal))
{
    if (successCriterionId.IsMatch(id))
    {
        // Critério de sucesso (SC): os testes podem citá-lo, mas ele não é requisito funcional.
        continue;
    }

    if (!fullId.IsMatch(id))
    {
        problems.Add($"{id}: identificador sem feature");
    }
    else if (!requirements.Contains(id))
    {
        problems.Add($"{id}: evidência sem requisito");
    }
}

foreach (var requirement in requirements.Where(r => !evidence.ContainsKey(r)))
{
    problems.Add($"{requirement}: sem evidência");
}

if (runVerifications)
{
    foreach (var (id, command) in verifications)
    {
        var code = RunCommand(command);
        if (code != 0)
        {
            problems.Add($"{id}: verificação falhou (código {code})");
        }
    }
}

var matrix = BuildMatrix();
var matrixPath = Path.Combine(root, "docs", "matriz-requisitos.md");

if (writeMatrix)
{
    Directory.CreateDirectory(Path.GetDirectoryName(matrixPath)!);
    File.WriteAllText(matrixPath, matrix);
    Console.WriteLine($"Matriz escrita em docs/matriz-requisitos.md: {requirements.Count} requisitos");
}
else if (File.Exists(matrixPath) && File.ReadAllText(matrixPath).ReplaceLineEndings("\n") != matrix)
{
    problems.Add("docs/matriz-requisitos.md desatualizada: rode \"dotnet run tools/rastreabilidade.cs -- --matriz\"");
}

foreach (var problem in problems)
{
    Console.WriteLine(problem);
}

Console.WriteLine($"{requirements.Count} requisitos, {requirements.Count(evidence.ContainsKey)} com evidência");
return problems.Count == 0 ? 0 : 1;

void AddEvidence(string id, string kind, string proof)
{
    if (!evidence.TryGetValue(id, out var kinds))
    {
        evidence[id] = kinds = [];
    }

    kinds.Add(kind);

    if (!proofs.TryGetValue(id, out var set))
    {
        proofs[id] = set = new SortedSet<string>(StringComparer.Ordinal);
    }

    set.Add(proof);
}

string Relative(string file) => Path.GetRelativePath(root, file).Replace('\\', '/');

// "tests/FiscalDocuments.UnitTests/Foo/BarTests.cs" -> "UnitTests"
string ProjectOf(string file)
{
    var parts = Relative(file).Split('/');
    return parts.Length > 2 ? parts[1].Replace("FiscalDocuments.", string.Empty, StringComparison.Ordinal) : parts[0];
}

// O nome do primeiro método (ou da classe, se o atributo vem antes dela) declarado depois do atributo.
string TestNameAfter(string source, int position)
{
    var method = methodDeclaration.Match(source, position);
    var type = typeDeclaration.Match(source, position);

    if (type.Success && (!method.Success || type.Index < method.Index))
    {
        return type.Groups[1].Value;
    }

    return method.Success ? method.Groups[1].Value : "?";
}

string BuildMatrix()
{
    var builder = new System.Text.StringBuilder();
    builder.Append("# Matriz requisito → prova\n\n");
    builder.Append("Gerada por `dotnet run tools/rastreabilidade.cs -- --matriz`. Não edite à mão.\n\n");
    builder.Append("| Requisito | Provas |\n|---|---|\n");

    foreach (var requirement in requirements)
    {
        var list = proofs.TryGetValue(requirement, out var set) ? string.Join("; ", set) : "sem prova";
        builder.Append("| ").Append(requirement).Append(" | ").Append(list).Append(" |\n");
    }

    var covered = requirements.Count(proofs.ContainsKey);
    builder.Append('\n').Append("Total: ").Append(requirements.Count).Append(" requisitos, ");
    builder.Append(covered == requirements.Count ? "todos com pelo menos uma prova." : $"{covered} com prova.");
    builder.Append('\n');

    return builder.ToString();
}

bool IsBuildOutput(string file)
{
    var parts = Path.GetRelativePath(root, file).Split(Path.DirectorySeparatorChar);
    return parts.Contains("bin") || parts.Contains("obj");
}

int RunCommand(string command)
{
    var startInfo = OperatingSystem.IsWindows()
        ? new ProcessStartInfo("cmd", ["/c", command])
        : new ProcessStartInfo("sh", ["-c", command]);
    startInfo.WorkingDirectory = root;
    startInfo.UseShellExecute = false;

    using var process = Process.Start(startInfo)!;
    process.WaitForExit();
    return process.ExitCode;
}
