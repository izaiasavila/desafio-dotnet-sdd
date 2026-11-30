using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>Pronto só com a conexão com o broker aberta (ADR 20). Não tenta conectar: só olha o estado.</summary>
public sealed class RabbitMqHealthCheck(RabbitMqConnection connection) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(connection.IsOpen ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy());
}
