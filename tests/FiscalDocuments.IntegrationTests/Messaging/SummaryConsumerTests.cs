using System.Net;
using System.Net.Http.Headers;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class SummaryConsumerTests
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
        await _probe.WaitForQueueAsync(_probe.SummaryQueue);
    }

    [TearDown]
    public async Task StopAsync()
    {
        await _probe.DisposeAsync();
        await _worker.DisposeAsync();
        await _database.DisposeAsync();
    }

    [Test]
    [Property("Requisito", "004/FR-006")]
    public async Task Eventos_de_dias_tipos_e_ufs_diferentes_somam_a_quantidade_e_o_valor_exatos()
    {
        await _probe.PublishEventAsync(Guid.CreateVersion7(), "Nfe", "2026-05-10", "PE", 100.10m);
        await _probe.PublishEventAsync(Guid.CreateVersion7(), "Nfe", "2026-05-10", "PE", 200.20m);
        await _probe.PublishEventAsync(Guid.CreateVersion7(), "Cte", "2026-05-10", "PE", 50m);
        await _probe.PublishEventAsync(Guid.CreateVersion7(), "Nfe", "2026-05-10", "SP", 1m);
        await _probe.PublishEventAsync(Guid.CreateVersion7(), "Nfse", "2026-05-11", "PE", 0.01m);

        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.TotalCountAsync(_database.ConnectionString) == 5);

        (await SummaryTestData.RowsAsync(_database.ConnectionString)).Should().Equal(
            new SummaryRow(new DateOnly(2026, 5, 10), "Cte", "PE", 1, 50m),
            new SummaryRow(new DateOnly(2026, 5, 10), "Nfe", "PE", 2, 300.30m),
            new SummaryRow(new DateOnly(2026, 5, 10), "Nfe", "SP", 1, 1m),
            new SummaryRow(new DateOnly(2026, 5, 11), "Nfse", "PE", 1, 0.01m));
    }

    [Test]
    [Property("Requisito", "004/FR-008")]
    public async Task O_mesmo_documento_com_identificadores_de_mensagem_diferentes_soma_uma_vez_so()
    {
        var documentId = Guid.CreateVersion7();

        for (var i = 0; i < 3; i++)
        {
            await _probe.PublishEventAsync(documentId, "Nfe", "2026-05-10", "PE", 10m, messageId: Guid.NewGuid().ToString());
        }

        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(_database.ConnectionString, documentId) == 1);
        await OutboxTestData.EventuallyAsync(async () => await _probe.CountAsync(_probe.SummaryQueue) == 0);
        await Task.Delay(500);

        (await SummaryTestData.RowsAsync(_database.ConnectionString)).Should().ContainSingle().Which.Should().Be(new SummaryRow(new DateOnly(2026, 5, 10), "Nfe", "PE", 1, 10m));
    }

    [Test]
    [Property("Requisito", "004/FR-010")]
    public async Task Valores_grandes_somam_exatos_sem_estourar()
    {
        for (var i = 0; i < 3; i++)
        {
            await _probe.PublishEventAsync(Guid.CreateVersion7(), "Nfse", "2026-05-12", "PE", 999999999999999.99m);
        }

        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.TotalCountAsync(_database.ConnectionString) == 3);

        (await SummaryTestData.RowsAsync(_database.ConnectionString)).Single().TotalAmount.Should().Be(2999999999999999.97m);
    }

    [Test]
    [Property("Requisito", "004/FR-010")]
    public async Task Um_documento_excluido_depois_continua_contado()
    {
        using var api = new ApiFactory(_database.ConnectionString);
        using var client = api.CreateClient();
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(new NfeSample().Build())), "file", "documento.xml");
        using var upload = new HttpRequestMessage(HttpMethod.Post, "/api/documents") { Content = content };
        upload.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.WithScopes("documents:write"));
        var id = System.Text.Json.JsonDocument.Parse(await (await client.SendAsync(upload)).Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetGuid();

        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(_database.ConnectionString, id) == 1);

        using var delete = new HttpRequestMessage(HttpMethod.Delete, $"/api/documents/{id}");
        delete.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.WithScopes("documents:delete"));
        (await client.SendAsync(delete)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await SummaryTestData.TotalCountAsync(_database.ConnectionString)).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "004/FR-007")]
    public async Task Falha_ao_gravar_a_soma_desfaz_o_registro_do_documento_e_a_mensagem_e_somada_depois_que_a_causa_some()
    {
        var documentId = Guid.CreateVersion7();
        await OutboxTestData.ExecuteAsync(_database.ConnectionString, "ALTER TABLE daily_summaries ADD CONSTRAINT ck_soma_falha CHECK (false) NOT VALID");

        await _probe.PublishEventAsync(documentId, "Nfe", "2026-05-13", "PE", 10m);
        await Task.Delay(TimeSpan.FromSeconds(1));

        (await SummaryTestData.SummarizedCountAsync(_database.ConnectionString, documentId)).Should().Be(0);
        (await SummaryTestData.RowsAsync(_database.ConnectionString)).Should().BeEmpty();

        await OutboxTestData.ExecuteAsync(_database.ConnectionString, "ALTER TABLE daily_summaries DROP CONSTRAINT ck_soma_falha");

        await OutboxTestData.EventuallyAsync(async () => await SummaryTestData.SummarizedCountAsync(_database.ConnectionString, documentId) == 1);
        (await SummaryTestData.RowsAsync(_database.ConnectionString)).Single().DocumentCount.Should().Be(1);
    }
}
