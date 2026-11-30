using FiscalDocuments.Application.Outbox.PublishPending;
using FiscalDocuments.Infrastructure.Messaging;
using MediatR;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Worker.Services;

/// <summary>Publica o outbox em lotes. Com o lote vazio ou interrompido, espera o intervalo antes de olhar de novo.</summary>
public sealed partial class OutboxPublisherService(
    IServiceScopeFactory scopes,
    RabbitMqConnection connection,
    IOptions<WorkerSettings> settings,
    ILogger<OutboxPublisherService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var outbox = settings.Value.Outbox;
        var interval = TimeSpan.FromMilliseconds(outbox.PollIntervalMilliseconds ?? 2000);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await connection.GetAsync(stoppingToken);

                await using var scope = scopes.CreateAsyncScope();
                var result = await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new PublishPendingCommand(outbox.BatchSize ?? 100), stoppingToken);

                if (result.Published > 0)
                {
                    LogPublished(logger, result.Published);
                }

                if (result.Published == 0 || result.Failed)
                {
                    await Task.Delay(interval, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                // Só o tipo: a mensagem de uma exceção pode repetir um valor de fora.
                LogFailed(logger, exception.GetType().Name);
                await Task.Delay(interval, stoppingToken);
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Outbox: {Count} eventos publicados.")]
    private static partial void LogPublished(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox: falha ao publicar o lote ({ErrorType}); nova tentativa no próximo intervalo.")]
    private static partial void LogFailed(ILogger logger, string errorType);
}
