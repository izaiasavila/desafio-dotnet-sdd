using FiscalDocuments.Application.Outbox.CleanSent;
using FiscalDocuments.Infrastructure.Messaging;
using MediatR;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Worker.Services;

/// <summary>Apaga os eventos enviados além da retenção: na subida e depois a cada hora.</summary>
public sealed partial class OutboxCleanupService(
    IServiceScopeFactory scopes,
    IOptions<WorkerSettings> settings,
    ILogger<OutboxCleanupService> logger) : BackgroundService
{
    public static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var deleted = await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new CleanSentCommand(settings.Value.Outbox.RetentionDays ?? 7), stoppingToken);

                if (deleted > 0)
                {
                    LogDeleted(logger, deleted);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                LogFailed(logger, exception.GetType().Name);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Outbox: {Count} eventos enviados apagados pela retenção.")]
    private static partial void LogDeleted(ILogger logger, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox: falha na limpeza ({ErrorType}).")]
    private static partial void LogFailed(ILogger logger, string errorType);
}
