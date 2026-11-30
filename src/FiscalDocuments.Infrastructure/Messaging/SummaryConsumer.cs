using System.Globalization;
using FiscalDocuments.Application.Events;
using FiscalDocuments.Application.Summaries.AddToSummary;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>
/// Consome a fila do resumo com confirmação manual e trata as falhas pelo ADR 12 (research.md R5):
/// <list type="bullet">
/// <item>fora do contrato: cópia sem corpo para a fila de rejeitadas;</item>
/// <item>somada ou já somada: confirma;</item>
/// <item>falha: cópia para a próxima espera ou para a fila de erro, com o contador e só os cabeçalhos conhecidos.</item>
/// </list>
/// A original só é confirmada depois da confirmação da cópia, sem retorno por falta de rota; senão volta para a fila.
/// </summary>
public sealed partial class SummaryConsumer(
    RabbitMqConnection connection,
    MessagingTopology topology,
    IServiceScopeFactory scopes,
    TimeProvider clock,
    ILogger<SummaryConsumer> logger) : IAsyncDisposable
{
    private readonly RetryPolicy _policy = new(topology.RetryDelays);
    private IChannel? _channel;
    private IChannel? _publisher;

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
        await CloseAsync(_publisher);
        await CloseAsync(_channel);
    }

    private async Task OnReceivedAsync(object sender, BasicDeliverEventArgs delivery)
    {
        var channel = ((AsyncEventingBasicConsumer)sender).Channel;
        var contract = DocumentReceivedContract.Parse(delivery.Body.ToArray());

        if (contract.Event is null)
        {
            var code = RejectReasons.Code(contract.Reason!.Value);
            var rejected = new BasicProperties
            {
                MessageId = MessageSanitizer.SafeMessageId(delivery.BasicProperties.MessageId),
                Type = MessageSanitizer.SafeType(delivery.BasicProperties.Type),
                DeliveryMode = DeliveryModes.Persistent,
                Headers = new Dictionary<string, object?>
                {
                    ["x-reject-reason"] = code,
                    ["x-rejected-at"] = clock.GetUtcNow().ToString("O", CultureInfo.InvariantCulture),
                },
            };

            LogRejected(logger, code);
            await ForwardAsync(channel, delivery, topology.RejectedQueue, rejected, ReadOnlyMemory<byte>.Empty);

            return;
        }

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new AddToSummaryCommand(contract.Event));
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        }
        catch (Exception exception) when (exception is not (AlreadyClosedException or OperationInterruptedException))
        {
            var decision = _policy.Decide(MessageSanitizer.AttemptsOf(delivery.BasicProperties.Headers));
            var target = decision.Destination == RetryDestination.Wait
                ? topology.WaitQueue(decision.DelayMilliseconds!.Value)
                : topology.ErrorQueue;
            var headers = MessageSanitizer.KnownHeaders(delivery.BasicProperties.Headers).ToDictionary(pair => pair.Key, pair => (object?)pair.Value);
            headers[MessageSanitizer.AttemptHeader] = decision.Attempt;
            var copy = new BasicProperties
            {
                MessageId = MessageSanitizer.SafeMessageId(delivery.BasicProperties.MessageId),
                Type = MessageSanitizer.SafeType(delivery.BasicProperties.Type),
                ContentType = "application/json",
                DeliveryMode = DeliveryModes.Persistent,
                Headers = headers,
            };

            LogFailed(logger, contract.Event.DocumentId, decision.Attempt, decision.Destination.ToString(), exception.GetType().Name);
            await ForwardAsync(channel, delivery, target, copy, delivery.Body);
        }
    }

    /// <summary>Publica a cópia e só então confirma a original. Sem confirmação da cópia, a original volta para a fila.</summary>
    private async Task ForwardAsync(IChannel channel, BasicDeliverEventArgs delivery, string queue, BasicProperties properties, ReadOnlyMemory<byte> body)
    {
        try
        {
            var publisher = await PublisherAsync();
            await publisher.BasicPublishAsync(string.Empty, queue, mandatory: true, properties, body);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        }
        catch (Exception exception) when (exception is PublishException or AlreadyClosedException or OperationInterruptedException)
        {
            LogForwardFailed(logger, exception.GetType().Name);
            await CloseAsync(_publisher);
            _publisher = null;
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
        }
    }

    private async Task<IChannel> PublisherAsync()
    {
        if (_publisher is { IsOpen: true } open)
        {
            return open;
        }

        var conn = await connection.GetAsync(CancellationToken.None);
        _publisher = await conn.CreateChannelAsync(new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true));

        return _publisher;
    }

    private static async Task CloseAsync(IChannel? channel)
    {
        if (channel is null)
        {
            return;
        }

        try
        {
            await channel.DisposeAsync();
        }
        catch (Exception exception) when (exception is AlreadyClosedException or OperationInterruptedException)
        {
            // O canal já caiu.
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Resumo: mensagem fora do contrato ({Reason}), enviada às rejeitadas sem o corpo.")]
    private static partial void LogRejected(ILogger logger, string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Resumo: falha ao somar o documento {DocumentId} (tentativa {Attempt}, destino {Destination}, {ErrorType}).")]
    private static partial void LogFailed(ILogger logger, Guid documentId, int attempt, string destination, string errorType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Resumo: a cópia não foi confirmada ({ErrorType}); a original volta para a fila.")]
    private static partial void LogForwardFailed(ILogger logger, string errorType);
}
