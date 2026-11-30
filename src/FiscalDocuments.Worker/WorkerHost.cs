using System.Globalization;
using FiscalDocuments.Application;
using FiscalDocuments.Infrastructure;
using FiscalDocuments.Infrastructure.Health;
using FiscalDocuments.Infrastructure.Messaging;
using FiscalDocuments.Worker.Services;

namespace FiscalDocuments.Worker;

/// <summary>
/// Monta o host do Worker sem iniciá-lo. O ponto de entrada só chama esta classe, e os testes de integração a
/// usam para subir o Worker real com configuração e serviços próprios.
/// </summary>
public static class WorkerHost
{
    public const int DefaultHealthPort = 5090;

    public static WebApplication Build(string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);

        var port = builder.Configuration.GetValue<int?>("Worker:Health:Port") ?? DefaultHealthPort;
        builder.WebHost.UseUrls(string.Create(CultureInfo.InvariantCulture, $"http://0.0.0.0:{port}"));

        builder.Services.AddApplication(FiscalDocuments.Application.DependencyInjection.IsWorkerUseCase);
        builder.Services.AddPersistence(builder.Configuration);
        builder.Services.AddMessaging(builder.Configuration);
        builder.Services.AddFiscalHealth<DatabaseHealthCheck>();

        // A ordem importa: as migrations terminam antes de os outros serviços começarem.
        builder.Services.AddHostedService<MigrationsHostedService>();
        builder.Services.AddHostedService<OutboxPublisherService>();
        builder.Services.AddHostedService<OutboxCleanupService>();
        builder.Services.AddHostedService<SummaryConsumerService>();

        var app = builder.Build();

        // O host web existe só para a saúde, numa porta própria (ADR 20).
        app.MapHealth();

        return app;
    }

    /// <summary>
    /// O modo <c>reprocess-errors</c>: monta o host sem iniciar os serviços, devolve as mensagens da fila de erro e
    /// termina. Não publica o outbox nem consome o resumo.
    /// </summary>
    public static async Task<int> ReprocessErrorsAsync(string[] args, Action<WebApplicationBuilder>? configure = null, CancellationToken cancellationToken = default)
    {
        await using var app = Build(args, configure);

        return await app.Services.GetRequiredService<ReprocessErrorsRunner>().RunAsync(cancellationToken);
    }
}
