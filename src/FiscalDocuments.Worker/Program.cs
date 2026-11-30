namespace FiscalDocuments.Worker;

/// <summary>
/// O ponto de entrada não se chama <c>Program</c> e não usa instruções de nível superior, para não colidir
/// com o <c>Program</c> público da Api nos testes de integração.
/// </summary>
internal static class WorkerEntryPoint
{
    public static async Task Main(string[] args)
    {
        var app = WorkerHost.Build(args);

        await app.RunAsync();
    }
}
