using FiscalDocuments.IntegrationTests.Infrastructure;
using RabbitMQ.Client;

namespace FiscalDocuments.IntegrationTests.Environment;

public sealed class BrokerSmokeTests
{
    [Test]
    [Property("Requisito", "001/FR-015")]
    [Property("Requisito", "001/FR-016")]
    public async Task O_broker_do_ambiente_de_teste_aceita_conexao_e_canal()
    {
        var factory = new ConnectionFactory { Uri = new Uri(TestEnvironment.RabbitMqUri) };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        connection.IsOpen.Should().BeTrue();
        channel.IsOpen.Should().BeTrue();
    }
}
