using System.Net;
using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class BrokerOutageTests
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    private static async Task<HttpStatusCode> StatusAsync(string url)
    {
        using var response = await Http.GetAsync(url);

        return response.StatusCode;
    }

    [SetUp]
    public void IgnoreWithLocalBroker() => DedicatedBroker.IgnoreWithLocalBroker();

    [Test]
    [Property("Requisito", "004/FR-021")]
    [Property("Requisito", "004/SC-005")]
    public async Task Worker_que_sobe_sem_broker_conecta_publica_e_consome_quando_o_broker_volta()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (port, uri) = DedicatedBroker.ReserveAddress();
        await using var worker = await WorkerTestHost.StartAsync(database.ConnectionString, rabbitMqUri: uri);

        (await StatusAsync(worker.HealthUrl + "/health/live")).Should().Be(HttpStatusCode.OK);
        (await StatusAsync(worker.HealthUrl + "/health/ready")).Should().Be(HttpStatusCode.ServiceUnavailable);
        var documentId = Guid.CreateVersion7();
        await OutboxTestData.InsertAsync(database.ConnectionString, OutboxTestData.Payload(documentId));

        await using var broker = DedicatedBroker.Create(port);
        await broker.StartAsync();

        await OutboxTestData.EventuallyAsync(
            async () => await SummaryTestData.SummarizedCountAsync(database.ConnectionString, documentId) == 1,
            TimeSpan.FromSeconds(30),
            "o Worker conecta, publica o pendente e consome em até 30 segundos depois que o broker volta");
        (await StatusAsync(worker.HealthUrl + "/health/ready")).Should().Be(HttpStatusCode.OK);
    }

    [Test]
    [Property("Requisito", "004/FR-021")]
    public async Task Broker_reiniciado_no_meio_retoma_a_publicacao_e_o_consumo_sem_perder_evento()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (port, uri) = DedicatedBroker.ReserveAddress();
        await using var broker = DedicatedBroker.Create(port);
        await broker.StartAsync();
        await using var worker = await WorkerTestHost.StartAsync(database.ConnectionString, rabbitMqUri: uri);

        var before = Guid.CreateVersion7();
        await OutboxTestData.InsertAsync(database.ConnectionString, OutboxTestData.Payload(before));
        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(database.ConnectionString, before) == 1, TimeSpan.FromSeconds(30));

        await broker.StopAsync();
        await OutboxTestData.EventuallyAsync(async () => await StatusAsync(worker.HealthUrl + "/health/ready") == HttpStatusCode.ServiceUnavailable, TimeSpan.FromSeconds(10));
        var during = Guid.CreateVersion7();
        await OutboxTestData.InsertAsync(database.ConnectionString, OutboxTestData.Payload(during));
        await broker.StartAsync();

        await OutboxTestData.EventuallyAsync(
            async () => await SummaryTestData.SummarizedCountAsync(database.ConnectionString, during) == 1,
            TimeSpan.FromSeconds(60),
            "publicação e consumo retomam depois que o broker volta");
        (await SummaryTestData.TotalCountAsync(database.ConnectionString)).Should().Be(2);
    }
}
