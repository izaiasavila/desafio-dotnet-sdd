using System.Text;
using FiscalDocuments.IntegrationTests.Infrastructure;
using RabbitMQ.Client;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class MessageDurabilityTests
{
    private const string BreakSummary = "ALTER TABLE daily_summaries ADD CONSTRAINT ck_dura CHECK (false) NOT VALID";
    private const string FixSummary = "ALTER TABLE daily_summaries DROP CONSTRAINT ck_dura";

    private static Dictionary<string, string?> Delays(string delays) => new() { ["Worker:Consumer:RetryDelaysMilliseconds"] = delays };

    [Test]
    [Property("Requisito", "004/FR-026")]
    public async Task A_mensagem_que_espera_sobrevive_a_parar_o_worker_e_e_somada_quando_ele_volta()
    {
        await using var database = await TestDatabase.CreateAsync();
        var prefix = WorkerTestHost.NewPrefix();
        var documentId = Guid.CreateVersion7();
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, prefix);

        await using (var first = await WorkerTestHost.StartAsync(database.ConnectionString, prefix, overrides: Delays("3000,6000,9000")))
        {
            await probe.WaitForTopologyAsync(9000);
            await OutboxTestData.ExecuteAsync(database.ConnectionString, BreakSummary);
            await probe.PublishEventAsync(documentId, "Nfe", "2026-05-10", "PE", 10m);
            await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.WaitQueue(3000)) == 1);
        }

        await OutboxTestData.ExecuteAsync(database.ConnectionString, FixSummary);
        await Task.Delay(3500);

        await using var second = await WorkerTestHost.StartAsync(database.ConnectionString, prefix, overrides: Delays("3000,6000,9000"));
        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(database.ConnectionString, documentId) == 1);
        (await SummaryTestData.TotalCountAsync(database.ConnectionString)).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "004/FR-026")]
    public async Task Mudar_os_tempos_de_espera_nao_perde_a_mensagem_que_esta_esperando()
    {
        await using var database = await TestDatabase.CreateAsync();
        var prefix = WorkerTestHost.NewPrefix();
        var documentId = Guid.CreateVersion7();
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, prefix);

        await using (var first = await WorkerTestHost.StartAsync(database.ConnectionString, prefix, overrides: Delays("4000,8000")))
        {
            await probe.WaitForTopologyAsync(8000);
            await OutboxTestData.ExecuteAsync(database.ConnectionString, BreakSummary);
            await probe.PublishEventAsync(documentId, "Nfe", "2026-05-10", "PE", 10m);
            await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.WaitQueue(4000)) == 1);
        }

        await OutboxTestData.ExecuteAsync(database.ConnectionString, FixSummary);
        await using var second = await WorkerTestHost.StartAsync(database.ConnectionString, prefix);

        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(database.ConnectionString, documentId) == 1);
    }

    [Test]
    [Property("Requisito", "004/FR-026")]
    public async Task A_mensagem_na_fila_de_erro_sobrevive_a_parar_e_subir_o_worker()
    {
        await using var database = await TestDatabase.CreateAsync();
        var prefix = WorkerTestHost.NewPrefix();
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, prefix);

        await using (var first = await WorkerTestHost.StartAsync(database.ConnectionString, prefix))
        {
            await probe.WaitForTopologyAsync();
            await OutboxTestData.ExecuteAsync(database.ConnectionString, BreakSummary);
            await probe.PublishEventAsync(Guid.CreateVersion7(), "Nfe", "2026-05-10", "PE", 10m);
            await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.ErrorQueue) == 1);
        }

        await using var second = await WorkerTestHost.StartAsync(database.ConnectionString, prefix);
        await Task.Delay(1000);

        (await probe.CountAsync(probe.ErrorQueue)).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "004/SC-003")]
    public async Task A_mesma_mensagem_entregue_duas_vezes_a_dois_workers_soma_uma_vez_so()
    {
        await using var database = await TestDatabase.CreateAsync();
        var prefix = WorkerTestHost.NewPrefix();
        await using var first = await WorkerTestHost.StartAsync(database.ConnectionString, prefix);
        await using var second = await WorkerTestHost.StartAsync(database.ConnectionString, prefix);
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, prefix);
        await probe.WaitForTopologyAsync();
        var documentId = Guid.CreateVersion7();
        var messageId = Guid.NewGuid().ToString();

        await Task.WhenAll(
            probe.PublishEventAsync(documentId, "Nfe", "2026-05-10", "PE", 10m, messageId),
            probe.PublishEventAsync(documentId, "Nfe", "2026-05-10", "PE", 10m, messageId));

        await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.SummaryQueue) == 0);
        await Task.Delay(500);

        (await SummaryTestData.TotalCountAsync(database.ConnectionString)).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "004/FR-030")]
    public async Task A_mensagem_que_estoura_o_limite_de_entregas_vai_para_a_fila_de_erro_com_o_corpo_original()
    {
        await using var database = await TestDatabase.CreateAsync();
        var prefix = WorkerTestHost.NewPrefix();
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, prefix);

        // O Worker declara a topologia com limite 2 e sai; quem entrega sem confirmar é o teste, como um Worker que cai.
        await using (var worker = await WorkerTestHost.StartAsync(database.ConnectionString, prefix, overrides: new Dictionary<string, string?> { ["Messaging:DeliveryLimit"] = "2" }))
        {
            await probe.WaitForTopologyAsync();
        }

        var body = Encoding.UTF8.GetBytes(OutboxTestData.Payload(Guid.CreateVersion7()));
        await probe.PublishRawAsync(body, Guid.NewGuid().ToString());

        for (var delivery = 0; delivery < 3; delivery++)
        {
            await probe.TakeWithoutAckAsync(probe.SummaryQueue);
        }

        await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.ErrorQueue) == 1);
        (await probe.PeekAsync(probe.ErrorQueue)).Single().Body.Should().Equal(body);
        (await probe.CountAsync(probe.SummaryQueue)).Should().Be(0);
    }
}
