using System.Text;
using RabbitMQ.Client;

namespace FiscalDocuments.IntegrationTests.Messaging;

/// <summary>Uma mensagem lida de uma fila, sem o corpo guardado em texto se não houver.</summary>
public sealed record ProbedMessage(byte[] Body, IReadOnlyDictionary<string, object?> Headers, string? MessageId, string? Type, bool Persistent)
{
    public string BodyText => Encoding.UTF8.GetString(Body);
}

/// <summary>
/// Olha e mexe no broker pelos olhos de quem testa: conta e lê mensagens das filas do Worker, publica uma
/// mensagem crua na exchange dos eventos e desliga a fila do resumo da exchange.
/// </summary>
public sealed class BrokerProbe : IAsyncDisposable
{
    private readonly IConnection _connection;
    private readonly string _prefix;

    private BrokerProbe(IConnection connection, string prefix)
    {
        _connection = connection;
        _prefix = prefix;
    }

    public string EventsExchange => $"{_prefix}.events";

    public string SummaryQueue => $"{_prefix}.summary";

    public string ErrorQueue => $"{_prefix}.summary.error";

    public string RejectedQueue => $"{_prefix}.summary.rejected";

    public string WaitQueue(int milliseconds) => $"{_prefix}.summary.wait.{milliseconds}";

    public static async Task<BrokerProbe> ConnectAsync(string uri, string prefix)
    {
        var factory = new ConnectionFactory { Uri = new Uri(uri) };

        return new BrokerProbe(await factory.CreateConnectionAsync(), prefix);
    }

    /// <summary>Espera até a fila existir, porque o Worker a declara na subida.</summary>
    public async Task WaitForQueueAsync(string queue, TimeSpan? timeout = null)
    {
        var limit = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(30));

        while (DateTime.UtcNow < limit)
        {
            if (await ExistsAsync(queue))
            {
                return;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"A fila {queue} não apareceu.");
    }

    /// <summary>
    /// Espera a topologia inteira do Worker: a fila do resumo já ligada à exchange dos eventos. A última coisa que o
    /// Worker declara é a última fila de espera, então esperar por ela garante as ligações feitas antes.
    /// </summary>
    public Task WaitForTopologyAsync(int lastDelayMilliseconds = 900, TimeSpan? timeout = null) =>
        WaitForQueueAsync(WaitQueue(lastDelayMilliseconds), timeout);

    public async Task<bool> ExistsAsync(string queue)
    {
        await using var channel = await _connection.CreateChannelAsync();

        try
        {
            await channel.QueueDeclarePassiveAsync(queue);

            return true;
        }
        catch (RabbitMQ.Client.Exceptions.OperationInterruptedException)
        {
            return false;
        }
    }

    public async Task<uint> CountAsync(string queue)
    {
        await using var channel = await _connection.CreateChannelAsync();

        return (await channel.QueueDeclarePassiveAsync(queue)).MessageCount;
    }

    /// <summary>Lê todas as mensagens da fila e as devolve, sem consumi-las.</summary>
    public async Task<IReadOnlyList<ProbedMessage>> PeekAsync(string queue)
    {
        await using var channel = await _connection.CreateChannelAsync();
        var messages = new List<ProbedMessage>();
        ulong lastTag = 0;

        while (await channel.BasicGetAsync(queue, autoAck: false) is { } result)
        {
            lastTag = result.DeliveryTag;
            var headers = result.BasicProperties.Headers?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? [];
            messages.Add(new ProbedMessage(
                result.Body.ToArray(),
                headers!,
                result.BasicProperties.MessageId,
                result.BasicProperties.Type,
                result.BasicProperties.DeliveryMode == DeliveryModes.Persistent));
        }

        if (lastTag > 0)
        {
            await channel.BasicNackAsync(lastTag, multiple: true, requeue: true);
        }

        return messages;
    }

    public async Task PublishRawAsync(byte[] body, string? messageId = null, string? type = "DocumentReceived", IDictionary<string, object?>? headers = null)
    {
        await using var channel = await _connection.CreateChannelAsync(new CreateChannelOptions(true, true));
        var properties = new BasicProperties
        {
            MessageId = messageId,
            Type = type,
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Headers = headers,
        };

        await channel.BasicPublishAsync(EventsExchange, "document.received", mandatory: true, properties, body);
    }

    public Task PublishEventAsync(Guid documentId, string type, string issueDate, string issuerUf, decimal totalAmount, string? messageId = null) =>
        PublishRawAsync(
            Encoding.UTF8.GetBytes(string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"{{\"documentId\":\"{documentId}\",\"type\":\"{type}\",\"issueDate\":\"{issueDate}\",\"issuerUf\":\"{issuerUf}\",\"totalAmount\":{totalAmount}}}")),
            messageId ?? Guid.NewGuid().ToString());

    public string ProbeQueue => $"{_prefix}.probe";

    /// <summary>
    /// Declara a exchange dos eventos (com os mesmos argumentos do Worker) e uma fila só do teste ligada a ela,
    /// que recebe uma cópia de cada evento publicado, mesmo com o consumidor do resumo rodando.
    /// </summary>
    public async Task DeclareProbeAsync()
    {
        await using var channel = await _connection.CreateChannelAsync();
        await channel.ExchangeDeclareAsync(EventsExchange, ExchangeType.Direct, durable: true);
        await channel.QueueDeclareAsync(ProbeQueue, durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync(ProbeQueue, EventsExchange, "document.received");
    }

    /// <summary>Publica direto numa fila, pela exchange padrão, como se a mensagem tivesse chegado lá pelo Worker.</summary>
    public async Task PublishToQueueAsync(string queue, byte[] body, string? messageId = null)
    {
        await using var channel = await _connection.CreateChannelAsync(new CreateChannelOptions(true, true));
        var properties = new BasicProperties
        {
            MessageId = messageId ?? Guid.NewGuid().ToString(),
            Type = "DocumentReceived",
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            Headers = new Dictionary<string, object?> { ["x-attempt"] = 4 },
        };

        await channel.BasicPublishAsync(string.Empty, queue, mandatory: true, properties, body);
    }

    /// <summary>Desliga a fila do resumo da exchange: os eventos publicados depois não têm rota.</summary>
    public async Task UnbindSummaryAsync()
    {
        await using var channel = await _connection.CreateChannelAsync();
        await channel.QueueUnbindAsync(SummaryQueue, EventsExchange, "document.received");
    }

    public async Task BindSummaryAsync()
    {
        await using var channel = await _connection.CreateChannelAsync();
        await channel.QueueBindAsync(SummaryQueue, EventsExchange, "document.received");
    }

    /// <summary>Pega uma mensagem sem confirmar e fecha o canal, como um Worker que cai com ela em mãos.</summary>
    public async Task<bool> TakeWithoutAckAsync(string queue)
    {
        await using var channel = await _connection.CreateChannelAsync();
        var result = await channel.BasicGetAsync(queue, autoAck: false);

        return result is not null;
    }

    /// <summary>Declara de novo a fila de erro com os argumentos do Worker e a liga à exchange de mensagens mortas.</summary>
    public async Task DeclareErrorQueueAsync()
    {
        await using var channel = await _connection.CreateChannelAsync();
        await channel.QueueDeclareAsync(ErrorQueue, durable: true, exclusive: false, autoDelete: false, new Dictionary<string, object?>
        {
            ["x-queue-type"] = "quorum",
            ["x-delivery-limit"] = -1,
        });
        await channel.QueueBindAsync(ErrorQueue, $"{_prefix}.dead", "error");
    }

    public async Task DeleteQueueAsync(string queue)
    {
        await using var channel = await _connection.CreateChannelAsync();
        await channel.QueueDeleteAsync(queue);
    }

    public async Task PurgeAsync(string queue)
    {
        await using var channel = await _connection.CreateChannelAsync();
        await channel.QueuePurgeAsync(queue);
    }

    public async ValueTask DisposeAsync() => await _connection.DisposeAsync();
}
