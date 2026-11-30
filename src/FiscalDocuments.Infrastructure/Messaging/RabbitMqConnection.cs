using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>
/// A conexão do Worker com o RabbitMQ (research.md R11). Na subida, tenta até conseguir, sem derrubar o processo.
/// Depois, a recuperação automática do cliente reconecta e redeclara a topologia. A URI nunca vai para o log.
/// </summary>
public sealed partial class RabbitMqConnection(
    IConfiguration configuration,
    MessagingTopology topology,
    ILogger<RabbitMqConnection> logger) : IAsyncDisposable
{
    public const string ConnectionStringName = "RabbitMq";

    public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(2);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    public bool IsOpen => _connection?.IsOpen == true;

    public async Task<IConnection> GetAsync(CancellationToken cancellationToken)
    {
        if (_connection is { } existing)
        {
            return existing;
        }

        await _gate.WaitAsync(cancellationToken);

        try
        {
            while (_connection is null)
            {
                try
                {
                    var factory = new ConnectionFactory
                    {
                        Uri = new Uri(configuration.GetConnectionString(ConnectionStringName)!),
                        AutomaticRecoveryEnabled = true,
                        TopologyRecoveryEnabled = true,
                        NetworkRecoveryInterval = RetryInterval,
                        ClientProvidedName = "fiscal-documents-worker",
                    };

                    var connection = await factory.CreateConnectionAsync(cancellationToken);
                    await topology.DeclareAsync(connection, cancellationToken);
                    _connection = connection;
                    LogConnected(logger);
                }
                catch (BrokerUnreachableException)
                {
                    LogUnreachable(logger, RetryInterval.TotalSeconds);
                    await Task.Delay(RetryInterval, cancellationToken);
                }
            }

            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }

        _gate.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Conectado ao RabbitMQ e topologia declarada.")]
    private static partial void LogConnected(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "RabbitMQ indisponível; nova tentativa em {Seconds} segundos.")]
    private static partial void LogUnreachable(ILogger logger, double seconds);
}
