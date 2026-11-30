using System.Globalization;

namespace FiscalDocuments.Worker;

/// <summary>
/// O ponto de entrada não se chama <c>Program</c> e não usa instruções de nível superior, para não colidir
/// com o <c>Program</c> público da Api nos testes de integração.
/// </summary>
internal static class WorkerEntryPoint
{
    public const string ReprocessErrors = "reprocess-errors";

    public static async Task<int> Main(string[] args)
    {
        if (args.Contains(ReprocessErrors, StringComparer.Ordinal))
        {
            var moved = await WorkerHost.ReprocessErrorsAsync([.. args.Where(arg => arg != ReprocessErrors)]);
            Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Mensagens devolvidas da fila de erro: {moved}"));

            return 0;
        }

        var app = WorkerHost.Build(args);
        await app.RunAsync();

        return 0;
    }
}
