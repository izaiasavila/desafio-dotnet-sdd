using System.Text;
using FiscalDocuments.IntegrationTests.Infrastructure;
using RabbitMQ.Client;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class ConsumerFailureTests
{
    private const string BreakSummary = "ALTER TABLE daily_summaries ADD CONSTRAINT ck_falha CHECK (false) NOT VALID";
    private const string FixSummary = "ALTER TABLE daily_summaries DROP CONSTRAINT ck_falha";

    private TestDatabase _database = null!;
    private WorkerTestHost _worker = null!;
    private BrokerProbe _probe = null!;

    [SetUp]
    public async Task StartAsync()
    {
        _database = await TestDatabase.CreateAsync();
        _worker = await WorkerTestHost.StartAsync(_database.ConnectionString);
        _probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, _worker.Prefix);
        await _probe.WaitForTopologyAsync();
    }

    [TearDown]
    public async Task StopAsync()
    {
        await _probe.DisposeAsync();
        await _worker.DisposeAsync();
        await _database.DisposeAsync();
    }

    [Test]
    [Property("Requisito", "004/FR-013")]
    public async Task Falha_passageira_espera_e_e_somada_uma_vez_so()
    {
        await OutboxTestData.ExecuteAsync(_database.ConnectionString, BreakSummary);
        var documentId = Guid.CreateVersion7();

        await _probe.PublishEventAsync(documentId, "Nfe", "2026-05-10", "PE", 10m);
        await Task.Delay(400);
        await OutboxTestData.ExecuteAsync(_database.ConnectionString, FixSummary);

        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(_database.ConnectionString, documentId) == 1);
        await Task.Delay(1500);

        (await SummaryTestData.TotalCountAsync(_database.ConnectionString)).Should().Be(1);
        (await _probe.CountAsync(_probe.ErrorQueue)).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "004/FR-013")]
    [Property("Requisito", "004/FR-014")]
    [Property("Requisito", "004/SC-006")]
    public async Task Falha_que_nao_passa_chega_a_fila_de_erro_com_o_corpo_original_quatro_tentativas_e_so_os_cabecalhos_conhecidos()
    {
        await OutboxTestData.ExecuteAsync(_database.ConnectionString, BreakSummary);
        var messageId = Guid.NewGuid().ToString();
        var body = Encoding.UTF8.GetBytes(OutboxTestData.Payload(Guid.CreateVersion7()));

        await _probe.PublishRawAsync(body, messageId, headers: new Dictionary<string, object?> { ["x-estranho"] = "valor de fora" });

        await OutboxTestData.EventuallyAsync(async () => await _probe.CountAsync(_probe.ErrorQueue) == 1);
        var copy = (await _probe.PeekAsync(_probe.ErrorQueue)).Single();

        copy.Body.Should().Equal(body);
        copy.MessageId.Should().Be(messageId);
        copy.Type.Should().Be("DocumentReceived");
        copy.Persistent.Should().BeTrue();
        copy.Headers.Keys.Should().BeEquivalentTo(["x-attempt", "x-dotnet-pub-seq-no"]);
        Convert.ToInt64(copy.Headers["x-dotnet-pub-seq-no"], System.Globalization.CultureInfo.InvariantCulture).Should().BePositive();
        Convert.ToInt32(copy.Headers["x-attempt"], System.Globalization.CultureInfo.InvariantCulture).Should().Be(4);
        (await _probe.CountAsync(_probe.SummaryQueue)).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "004/FR-015")]
    public async Task Sem_rota_para_a_copia_a_original_volta_para_a_fila_e_nao_se_perde()
    {
        await OutboxTestData.ExecuteAsync(_database.ConnectionString, BreakSummary);
        await _probe.DeleteQueueAsync(_probe.ErrorQueue);
        var body = Encoding.UTF8.GetBytes(OutboxTestData.Payload(Guid.CreateVersion7()));

        await _probe.PublishRawAsync(body, Guid.NewGuid().ToString());
        await Task.Delay(3000);

        (await _probe.ExistsAsync(_probe.ErrorQueue)).Should().BeFalse();

        await _probe.DeclareErrorQueueAsync();

        await OutboxTestData.EventuallyAsync(async () => await _probe.CountAsync(_probe.ErrorQueue) == 1);
        (await _probe.PeekAsync(_probe.ErrorQueue)).Single().Body.Should().Equal(body);
    }
}
