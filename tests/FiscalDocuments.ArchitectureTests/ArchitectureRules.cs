using System.Reflection;
using System.Xml.Linq;
using NetArchTest.Rules;

namespace FiscalDocuments.ArchitectureTests;

/// <summary>
/// As regras de camada de docs/arquitetura.md, seção "Camadas". Cada regra devolve as violações,
/// para o teste conferir que a solução real não tem nenhuma e que um assembly que viola a regra tem.
/// </summary>
internal static class ArchitectureRules
{
    public const string Domain = "FiscalDocuments.Domain";
    public const string Application = "FiscalDocuments.Application";
    public const string Infrastructure = "FiscalDocuments.Infrastructure";
    public const string Api = "FiscalDocuments.Api";
    public const string Worker = "FiscalDocuments.Worker";
    public const string LoadSeed = "FiscalDocuments.LoadSeed";

    private static readonly string[] ForbiddenInApplication =
        ["Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Npgsql", "RabbitMQ"];

    private static readonly string[] AllowedBaseLibraryPrefixes = ["System", "netstandard", "mscorlib", "Microsoft.CSharp"];

    public static Assembly Load(string name) => Assembly.Load(name);

    /// <summary>Projetos de FiscalDocuments.* que o assembly referencia e que não estão em <paramref name="allowed"/>.</summary>
    public static IReadOnlyList<string> ProjectReferencesOutside(Assembly assembly, params string[] allowed) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("FiscalDocuments.", StringComparison.Ordinal))
            .Where(name => !allowed.Contains(name))
            .ToList();

    /// <summary>Referências a algo que não é a biblioteca base do .NET: pacotes externos ou outros projetos.</summary>
    public static IReadOnlyList<string> NonBaseReferences(Assembly assembly) =>
        assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => !AllowedBaseLibraryPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();

    /// <summary>Tipos do assembly que dependem de ASP.NET Core, EF Core, Npgsql ou RabbitMQ.</summary>
    public static IReadOnlyList<string> TypesWithForbiddenDependencies(Assembly assembly)
    {
        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(ForbiddenInApplication).GetResult();

        return result.FailingTypeNames ?? [];
    }

    private static readonly string[] ForbiddenPackagePrefixes =
        ["Microsoft.AspNetCore", "Microsoft.EntityFrameworkCore", "Npgsql", "RabbitMQ"];

    /// <summary>Projetos de FiscalDocuments.* que o .csproj declara e que não estão em <paramref name="allowed"/>.</summary>
    public static IReadOnlyList<string> DeclaredProjectReferencesOutside(string project, params string[] allowed) =>
        DeclaredItems(project, "ProjectReference")
            .Select(include => Path.GetFileNameWithoutExtension(include.Replace('\\', '/')))
            .Where(name => !allowed.Contains(name))
            .ToList();

    /// <summary>Pacotes que o .csproj declara.</summary>
    public static IReadOnlyList<string> DeclaredPackages(string project) => DeclaredItems(project, "PackageReference");

    /// <summary>Pacotes declarados que são ASP.NET Core, EF Core, Npgsql ou RabbitMQ.</summary>
    public static IReadOnlyList<string> DeclaredForbiddenPackages(string project) =>
        DeclaredPackages(project)
            .Where(package => ForbiddenPackagePrefixes.Any(prefix => package.StartsWith(prefix, StringComparison.Ordinal)))
            .ToList();

    private static List<string> DeclaredItems(string project, string element)
    {
        // O semeador da carga é um projeto de apoio em tests/; os demais ficam em src/.
        var folder = project == LoadSeed ? "tests" : "src";
        var path = Path.Combine(RepositoryRoot(), folder, project, $"{project}.csproj");

        return XDocument.Load(path).Descendants(element)
            .Select(item => item.Attribute("Include")!.Value)
            .ToList();
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "FiscalDocuments.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Raiz do repositório não encontrada.");
    }
}
