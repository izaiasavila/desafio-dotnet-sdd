using FiscalDocuments.Application.Events;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>
/// Devolve ao fluxo as mensagens da fila de erro (research.md R10). Consome só a fila de erro: a de rejeitadas
/// fica intacta. Cada mensagem é publicada de volta na exchange dos eventos, sem o contador, com confirmação e
/// <c>mandatory</c>, e só então confirmada; interromper no meio devolve a mensagem em mãos à fila de erro.
/// </summary>
public sealed partial class ReprocessErrorsRunner(
    RabbitMqConnection connection,
    MessagingTopology topology,
    ILogger<ReprocessErrorsRunner> logger)
{
    public async Task<int> RunAsync(CancellationToken cancellationToken)
    {
        var conn = await connection.GetAsync(cancellationToken);
        await using var source = await conn.CreateChannelAsync(cancellationToken: cancellationToken);
        await using var publisher = await conn.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        var moved = 0;

        while (await source.BasicGetAsync(topology.ErrorQueue, autoAck: false, cancellationToken) is { } message)
        {
            var properties = new BasicProperties
            {
                MessageId = MessageSanitizer.SafeMessageId(message.BasicProperties.MessageId),
                Type = MessageSanitizer.SafeType(message.BasicProperties.Type),
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
            };

            await publisher.BasicPublishAsync(topology.EventsExchange, MessagingTopology.EventRoutingKey, mandatory: true, properties, message.Body, cancellationToken);
            await source.BasicAckAsync(message.DeliveryTag, multiple: false, cancellationToken);
            moved++;
        }

        LogMoved(logger, moved);

        return moved;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Reprocessamento: {Count} mensagens devolvidas da fila de erro.")]
    private static partial void LogMoved(ILogger logger, int count);
}
