using FiscalDocuments.Application.Events;
using RabbitMQ.Client;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>
/// Os nomes e a declaração da topologia de contracts/mensageria.md. Todas as filas são quorum e duráveis. A fila
/// do resumo manda para a fila de erro o que estoura o limite de entregas (FR-030), e as esperas devolvem as
/// mensagens à fila do resumo pela exchange da volta, com dead-letter <c>at-least-once</c>.
/// </summary>
public sealed class MessagingTopology(string prefix, int deliveryLimit, IReadOnlyList<int> retryDelays)
{
    public const string EventRoutingKey = "document.received";
    public const string RetryRoutingKey = "summary";
    public const string DeadRoutingKey = "error";

    public string EventsExchange => $"{prefix}.events";

    public string RetryExchange => $"{prefix}.retry";

    public string DeadExchange => $"{prefix}.dead";

    public string SummaryQueue => $"{prefix}.summary";

    public string ErrorQueue => $"{prefix}.summary.error";

    public string RejectedQueue => $"{prefix}.summary.rejected";

    public IReadOnlyList<int> RetryDelays => retryDelays;

    public string WaitQueue(int delayMilliseconds) => RetryPolicy.WaitQueueName(prefix, delayMilliseconds);

    public async Task DeclareAsync(IConnection connection, CancellationToken cancellationToken)
    {
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(EventsExchange, ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(RetryExchange, ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(DeadExchange, ExchangeType.Direct, durable: true, cancellationToken: cancellationToken);

        await DeclareQueueAsync(channel, SummaryQueue, new Dictionary<string, object?>
        {
            ["x-delivery-limit"] = deliveryLimit,
            ["x-dead-letter-exchange"] = DeadExchange,
            ["x-dead-letter-routing-key"] = DeadRoutingKey,
            ["x-dead-letter-strategy"] = "at-least-once",
            ["x-overflow"] = "reject-publish",
        }, cancellationToken);
        await channel.QueueBindAsync(SummaryQueue, EventsExchange, EventRoutingKey, cancellationToken: cancellationToken);
        await channel.QueueBindAsync(SummaryQueue, RetryExchange, RetryRoutingKey, cancellationToken: cancellationToken);

        await DeclareQueueAsync(channel, ErrorQueue, new Dictionary<string, object?> { ["x-delivery-limit"] = -1 }, cancellationToken);
        await channel.QueueBindAsync(ErrorQueue, DeadExchange, DeadRoutingKey, cancellationToken: cancellationToken);
        await DeclareQueueAsync(channel, RejectedQueue, new Dictionary<string, object?> { ["x-delivery-limit"] = -1 }, cancellationToken);

        foreach (var delay in retryDelays)
        {
            await DeclareQueueAsync(channel, WaitQueue(delay), new Dictionary<string, object?>
            {
                ["x-message-ttl"] = delay,
                ["x-dead-letter-exchange"] = RetryExchange,
                ["x-dead-letter-routing-key"] = RetryRoutingKey,
                ["x-dead-letter-strategy"] = "at-least-once",
                ["x-overflow"] = "reject-publish",
            }, cancellationToken);
        }
    }

    private static Task<QueueDeclareOk> DeclareQueueAsync(IChannel channel, string name, Dictionary<string, object?> arguments, CancellationToken cancellationToken)
    {
        arguments["x-queue-type"] = "quorum";

        return channel.QueueDeclareAsync(name, durable: true, exclusive: false, autoDelete: false, arguments, cancellationToken: cancellationToken);
    }
}
