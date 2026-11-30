using FiscalDocuments.Infrastructure.Messaging;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Worker.Services;

/// <summary>Liga o consumidor da fila do resumo quando o broker estiver disponível.</summary>
public sealed class SummaryConsumerService(SummaryConsumer consumer, IOptions<WorkerSettings> settings) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await consumer.StartAsync((ushort)(settings.Value.Consumer.Prefetch ?? 10), stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // O Worker está parando; o canal fecha no descarte do consumidor.
        }
    }
}
