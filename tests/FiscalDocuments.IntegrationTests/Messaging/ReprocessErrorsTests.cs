using System.Text;
using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class ReprocessErrorsTests
{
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

    private static byte[] Event(Guid documentId) => Encoding.UTF8.GetBytes(OutboxTestData.Payload(documentId));

    [Test]
    [Property("Requisito", "004/FR-018")]
    [Property("Requisito", "004/SC-003")]
    public async Task Devolve_so_a_fila_de_erro_e_cada_evento_soma_uma_vez_e_um_ja_somado_nao_muda_o_resumo()
    {
        var summed = Guid.CreateVersion7();
        await _probe.PublishEventAsync(summed, "Nfe", "2026-05-10", "PE", 100m);
        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(_database.ConnectionString, summed) == 1);

        var fresh = new[] { Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7() };
        foreach (var id in fresh)
        {
            await _probe.PublishToQueueAsync(_probe.ErrorQueue, Event(id));
        }

        await _probe.PublishToQueueAsync(_probe.ErrorQueue, Event(summed));
        await _probe.PublishRawAsync(Encoding.UTF8.GetBytes("isto não é json"));
        await OutboxTestData.EventuallyAsync(async () => await _probe.CountAsync(_probe.RejectedQueue) == 1);

        var moved = await WorkerTestHost.ReprocessAsync(_database.ConnectionString, _worker.Prefix);

        moved.Should().Be(4);
        (await _probe.CountAsync(_probe.ErrorQueue)).Should().Be(0);
        (await _probe.CountAsync(_probe.RejectedQueue)).Should().Be(1);
        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(_database.ConnectionString) == 4);
        await Task.Delay(500);
        (await SummaryTestData.TotalCountAsync(_database.ConnectionString)).Should().Be(4);
        (await SummaryTestData.RowsAsync(_database.ConnectionString)).Single().TotalAmount.Should().Be(400m);

        (await WorkerTestHost.ReprocessAsync(_database.ConnectionString, _worker.Prefix)).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "004/FR-019")]
    public async Task Cancelar_no_meio_nao_perde_nenhuma_mensagem()
    {
        var ids = Enumerable.Range(0, 60).Select(_ => Guid.CreateVersion7()).ToList();
        foreach (var id in ids)
        {
            await _probe.PublishToQueueAsync(_probe.ErrorQueue, Event(id));
        }

        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(30));
        try
        {
            await WorkerTestHost.ReprocessAsync(_database.ConnectionString, _worker.Prefix, cancel.Token);
        }
        catch (OperationCanceledException)
        {
            // Esperado: o reprocessamento foi interrompido.
        }

        await OutboxTestData.EventuallyAsync(async () =>
            await SummaryTestData.SummarizedCountAsync(_database.ConnectionString) + await _probe.CountAsync(_probe.ErrorQueue) == ids.Count);

        await WorkerTestHost.ReprocessAsync(_database.ConnectionString, _worker.Prefix);
        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(_database.ConnectionString) == ids.Count);
        (await SummaryTestData.TotalCountAsync(_database.ConnectionString)).Should().Be(ids.Count);
    }

    [Test]
    [Property("Requisito", "004/FR-030")]
    public async Task A_mensagem_que_estourou_o_limite_de_entregas_volta_pelo_reprocessamento_e_soma_uma_vez()
    {
        var documentId = Guid.CreateVersion7();

        // Chega à fila de erro pelo dead-letter do limite de entregas, com o corpo original e sem o contador.
        await _probe.PublishToQueueAsync(_probe.ErrorQueue, Event(documentId));

        (await WorkerTestHost.ReprocessAsync(_database.ConnectionString, _worker.Prefix)).Should().Be(1);

        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(_database.ConnectionString, documentId) == 1);
    }
}
