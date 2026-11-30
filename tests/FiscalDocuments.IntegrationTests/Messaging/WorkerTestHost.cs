using System.Net;
using System.Net.Sockets;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Worker;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.Messaging;

/// <summary>
/// O Worker real, com banco e RabbitMQ de teste: um prefixo de filas próprio, esperas curtas, lote pequeno e uma
/// porta de saúde livre. Nunca lê o <c>user-secrets</c> nem o <c>appsettings</c> de desenvolvimento de quem testa.
/// </summary>
public sealed class WorkerTestHost : IAsyncDisposable
{
    public const string DefaultRetryDelays = "300,600,900";

    private readonly WebApplication _app;

    private WorkerTestHost(WebApplication app, string prefix, int port)
    {
        _app = app;
        Prefix = prefix;
        HealthUrl = $"http://127.0.0.1:{port}";
    }

    public string Prefix { get; }

    public string HealthUrl { get; }

    public IServiceProvider Services => _app.Services;

    public static string NewPrefix() => "t" + Guid.NewGuid().ToString("N")[..12];

    public static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    /// <summary>Monta o host sem iniciar, para testes que querem ver a subida falhar.</summary>
    public static WebApplication Build(
        string connectionString,
        string? prefix = null,
        string? rabbitMqUri = null,
        IReadOnlyDictionary<string, string?>? overrides = null,
        Action<IServiceCollection>? configureServices = null,
        string[]? args = null)
    {
        var port = FreePort();

        return WorkerHost.Build(args ?? ["--environment=Development"], builder => Configure(builder, connectionString, prefix, rabbitMqUri, overrides, configureServices, port));
    }

    private static void Configure(
        WebApplicationBuilder builder,
        string connectionString,
        string? prefix,
        string? rabbitMqUri,
        IReadOnlyDictionary<string, string?>? overrides,
        Action<IServiceCollection>? configureServices,
        int port)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:FiscalDocuments"] = connectionString,
            ["ConnectionStrings:RabbitMq"] = rabbitMqUri ?? TestEnvironment.RabbitMqUri,
            ["Messaging:Prefix"] = prefix ?? NewPrefix(),
            ["Worker:Health:Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Worker:Outbox:BatchSize"] = "20",
            ["Worker:Outbox:PollIntervalMilliseconds"] = "100",
            ["Worker:Outbox:RetentionDays"] = "7",
            ["Worker:Consumer:Prefetch"] = "5",
            ["Worker:Consumer:RetryDelaysMilliseconds"] = DefaultRetryDelays,
        };

        builder.Configuration.AddInMemoryCollection(settings);

        if (overrides is not null)
        {
            builder.Configuration.AddInMemoryCollection(overrides);
        }

        configureServices?.Invoke(builder.Services);
    }

    /// <summary>Roda o modo de reprocessamento da fila de erro com a configuração de teste e devolve quantas mensagens voltaram.</summary>
    public static Task<int> ReprocessAsync(string connectionString, string prefix, CancellationToken cancellationToken = default) =>
        WorkerHost.ReprocessErrorsAsync(["--environment=Development"], builder => Configure(builder, connectionString, prefix, null, null, null, FreePort()), cancellationToken);

    public static async Task<WorkerTestHost> StartAsync(
        string connectionString,
        string? prefix = null,
        string? rabbitMqUri = null,
        IReadOnlyDictionary<string, string?>? overrides = null,
        Action<IServiceCollection>? configureServices = null)
    {
        var app = Build(connectionString, prefix, rabbitMqUri, overrides, configureServices);
        await app.StartAsync();
        var port = new Uri(app.Configuration["Worker:Health:Port"] is { } p ? $"http://127.0.0.1:{p}" : throw new InvalidOperationException()).Port;

        return new WorkerTestHost(app, app.Configuration["Messaging:Prefix"]!, port);
    }

    public async Task StopAsync() => await _app.StopAsync();

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _app.StopAsync();
        }
        finally
        {
            await _app.DisposeAsync();
        }
    }
}
