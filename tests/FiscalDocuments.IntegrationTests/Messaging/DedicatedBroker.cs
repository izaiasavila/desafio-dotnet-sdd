using DotNet.Testcontainers.Builders;
using FiscalDocuments.IntegrationTests.Infrastructure;
using Testcontainers.RabbitMq;

namespace FiscalDocuments.IntegrationTests.Messaging;

/// <summary>
/// Um RabbitMQ só do teste, com porta fixa no anfitrião, que o teste liga, para e reinicia sem afetar os outros.
/// Com o RabbitMQ local por variável de ambiente não há como controlar o servidor, e o teste é ignorado.
/// </summary>
public sealed class DedicatedBroker : IAsyncDisposable
{
    private readonly RabbitMqContainer _container;

    private DedicatedBroker(RabbitMqContainer container, int port)
    {
        _container = container;
        Port = port;
        Uri = $"amqp://rabbitmq:rabbitmq@127.0.0.1:{port}/";
    }

    public int Port { get; }

    public string Uri { get; }

    /// <summary>Uma URI para um servidor que não existe, a porta livre do futuro broker.</summary>
    public static (int Port, string Uri) ReserveAddress()
    {
        var port = WorkerTestHost.FreePort();

        return (port, $"amqp://rabbitmq:rabbitmq@127.0.0.1:{port}/");
    }

    public static void IgnoreWithLocalBroker()
    {
        if (TestEnvironment.UsesLocalRabbitMq)
        {
            Assert.Ignore("O RabbitMQ dos testes é um servidor local por variável de ambiente: não há como pará-lo e religá-lo daqui.");
        }
    }

    public static DedicatedBroker Create(int port)
    {
        var container = new RabbitMqBuilder(TestEnvironment.RabbitMqImage)
            .WithPortBinding(port, 5672)
            .WithWaitStrategy(Wait.ForUnixContainer().UntilMessageIsLogged("Server startup complete"))
            .Build();

        return new DedicatedBroker(container, port);
    }

    public Task StartAsync() => _container.StartAsync();

    public Task StopAsync() => _container.StopAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}
