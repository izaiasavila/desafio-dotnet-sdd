using FiscalDocuments.Application.Events;
using FiscalDocuments.Application.Summaries.AddToSummary;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>
/// Consome a fila do resumo com confirmação manual. A mensagem válida é somada e só então confirmada; a falha
/// devolve a mensagem ao broker. O tratamento de falhas do ADR 12 (esperas, erro e rejeitadas) chega na
/// User Story 4.
/// </summary>
public sealed partial class SummaryConsumer(
    RabbitMqConnection connection,
    MessagingTopology topology,
    IServiceScopeFactory scopes,
    ILogger<SummaryConsumer> logger) : IAsyncDisposable
{
    private IChannel? _channel;

    public async Task StartAsync(ushort prefetch, CancellationToken cancellationToken)
    {
        var conn = await connection.GetAsync(cancellationToken);
        _channel = await conn.CreateChannelAsync(cancellationToken: cancellationToken);
        await _channel.BasicQosAsync(0, prefetch, global: false, cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnReceivedAsync;
        await _channel.BasicConsumeAsync(topology.SummaryQueue, autoAck: false, consumer, cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
        }
    }

    private async Task OnReceivedAsync(object sender, BasicDeliverEventArgs delivery)
    {
        var channel = ((AsyncEventingBasicConsumer)sender).Channel;
        var contract = DocumentReceivedContract.Parse(delivery.Body.ToArray());

        if (contract.Event is null)
        {
            LogRejected(logger, RejectReasons.Code(contract.Reason!.Value));
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);

            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new AddToSummaryCommand(contract.Event));
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        }
        catch (Exception exception)
        {
            LogFailed(logger, contract.Event.DocumentId, exception.GetType().Name);
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Resumo: mensagem fora do contrato ({Reason}).")]
    private static partial void LogRejected(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Resumo: falha ao somar o documento {DocumentId} ({ErrorType}).")]
    private static partial void LogFailed(ILogger logger, Guid documentId, string errorType);
}
