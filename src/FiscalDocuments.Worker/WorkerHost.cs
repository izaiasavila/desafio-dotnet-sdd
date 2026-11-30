namespace FiscalDocuments.Worker;

/// <summary>
/// Monta o host do Worker sem iniciá-lo. O ponto de entrada só chama esta classe, e os testes de integração a
/// usam para subir o Worker real com configuração e serviços próprios.
/// </summary>
public static class WorkerHost
{
    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);

        return builder.Build();
    }
}
