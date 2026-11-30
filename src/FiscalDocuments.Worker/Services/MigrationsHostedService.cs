using FiscalDocuments.Infrastructure;

namespace FiscalDocuments.Worker.Services;

/// <summary>Aplica as migrations pendentes antes dos outros serviços, com o mesmo lock da Api (FR-024).</summary>
public sealed class MigrationsHostedService(IServiceProvider services) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => services.ApplyMigrationsAsync();

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
