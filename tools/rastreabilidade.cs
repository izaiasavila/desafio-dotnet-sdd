// Confere se todo requisito funcional (FR) das specs tem evidência.
// Uso: dotnet run tools/rastreabilidade.cs -- [--raiz <pasta>] [--executar-verificacoes]
// Contrato: specs/001-fundacao/contracts/rastreabilidade.md

using System.Diagnostics;
using System.Text.RegularExpressions;

var root = Directory.GetCurrentDirectory();
var runVerifications = false;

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
        default:
            Console.Error.WriteLine($"Argumento desconhecido: {args[i]}");
            return 2;
    }
}

var problems = new List<string>();
var requirements = new SortedSet<string>(StringComparer.Ordinal);
var evidence = new Dictionary<string, List<string>>(StringComparer.Ordinal);
var verifications = new List<(string Id, string Command)>();

var requirementLine = new Regex(@"^\s*-\s*\*\*(FR-\d{3})\*\*:", RegexOptions.Multiline);
var testMarker = new Regex(@"Property\(\s*""Requisito""\s*,\s*""([^""]+)""\s*\)");
var loadMarker = new Regex(@"Requisito:\s*([A-Za-z0-9/\-]+)");
var fullId = new Regex(@"^\d{3}/FR-\d{3}$");
var successCriterionId = new Regex(@"^\d{3}/SC-\d{3}$");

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
                AddEvidence(id, "verificação");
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

        foreach (Match match in testMarker.Matches(File.ReadAllText(file)))
        {
            AddEvidence(match.Groups[1].Value, "teste");
        }
    }

    var loadFolder = Path.Combine(testsFolder, "load");
    if (Directory.Exists(loadFolder))
    {
        foreach (var file in Directory.EnumerateFiles(loadFolder, "*.js"))
        {
            foreach (Match match in loadMarker.Matches(File.ReadAllText(file)))
            {
                AddEvidence(match.Groups[1].Value, "carga");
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

foreach (var problem in problems)
{
    Console.WriteLine(problem);
}

Console.WriteLine($"{requirements.Count} requisitos, {requirements.Count(evidence.ContainsKey)} com evidência");
return problems.Count == 0 ? 0 : 1;

void AddEvidence(string id, string kind)
{
    if (!evidence.TryGetValue(id, out var kinds))
    {
        evidence[id] = kinds = [];
    }

    kinds.Add(kind);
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
