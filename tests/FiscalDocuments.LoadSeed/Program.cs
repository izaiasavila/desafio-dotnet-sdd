using System.Globalization;
using FiscalDocuments.LoadSeed;
using Microsoft.Extensions.Configuration;

// Semeador da massa inicial da carga (specs/005-qualidade-e-performance, contracts/carga.md).
// A conexão e as chaves vêm só de variáveis de ambiente (ConnectionStrings__FiscalDocuments, Encryption__*).
// Sem tipo "Program": o do semeador não pode colidir com o da API nos projetos de teste que enxergam os dois.
internal static class SeedEntryPoint
{
    private static async Task<int> Main(string[] args)
    {
        var quantity = Option(args, "--quantidade", 100_000);
        var seed = Option(args, "--semente", MassGenerator.DefaultSeed);
        var parallelism = Option(args, "--paralelismo", 8);

        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();

        await using var services = MassSeeder.BuildServices(configuration);
        var result = await MassSeeder.RunAsync(services, quantity, seed, parallelism);

        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Documentos semeados: {result.Sent} em {result.Duration.TotalSeconds:F1} s"));

        if (result.Rejected > 0)
        {
            Console.Error.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Documentos recusados: {result.Rejected}"));

            return 1;
        }

        return 0;
    }

    private static int Option(string[] args, string name, int fallback)
    {
        var position = Array.IndexOf(args, name);

        return position >= 0 && position + 1 < args.Length && int.TryParse(args[position + 1], CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;
    }
}
