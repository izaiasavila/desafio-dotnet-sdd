using System.Text;
using FiscalDocuments.Application.Documents.Ports;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>
/// Publica o evento do outbox com confirmação do broker e <c>mandatory</c> (research.md R3). A chamada só volta
/// depois da confirmação; nack, retorno por falta de rota ou canal fechado viram <see cref="PublishFailedException"/>.
/// </summary>
public sealed class RabbitMqEventPublisher(RabbitMqConnection connection, MessagingTopology topology) : IEventPublisher, IAsyncDisposable
{
    private IChannel? _channel;

    public async Task PublishAsync(PendingEvent pending, CancellationToken cancellationToken)
    {
        try
        {
            var channel = await ChannelAsync(cancellationToken);
            var properties = new BasicProperties
            {
                MessageId = pending.Id.ToString(),
                Type = pending.Type,
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
            };

            await channel.BasicPublishAsync(
                topology.EventsExchange,
                MessagingTopology.EventRoutingKey,
                mandatory: true,
                properties,
                Encoding.UTF8.GetBytes(pending.Payload),
                cancellationToken);
        }
        catch (Exception exception) when (exception is PublishException or AlreadyClosedException or OperationInterruptedException or BrokerUnreachableException)
        {
            await ResetAsync();

            throw new PublishFailedException("O broker não confirmou a publicação do evento.", exception);
        }
    }

    public async ValueTask DisposeAsync() => await ResetAsync();

    private async Task<IChannel> ChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true } open)
        {
            return open;
        }

        await ResetAsync();
        var conn = await connection.GetAsync(cancellationToken);
        _channel = await conn.CreateChannelAsync(new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true), cancellationToken);

        return _channel;
    }

    private async Task ResetAsync()
    {
        if (_channel is not null)
        {
            try
            {
                await _channel.DisposeAsync();
            }
            catch (Exception exception) when (exception is AlreadyClosedException or OperationInterruptedException)
            {
                // O canal já caiu: nada a fechar.
            }

            _channel = null;
        }
    }
}
