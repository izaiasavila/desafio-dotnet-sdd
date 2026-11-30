using System.Net;
using System.Text.Json;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class OutboxPublisherTests
{
    private static readonly string[] EventFields = ["documentId", "type", "issueDate", "issuerUf", "totalAmount"];

    private TestDatabase _database = null!;

    [SetUp]
    public async Task CreateDatabaseAsync() => _database = await TestDatabase.CreateAsync();

    [TearDown]
    public async Task DropDatabaseAsync() => await _database.DisposeAsync();

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string xml)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(xml)), "file", "documento.xml");
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/documents") { Content = content };
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", TestTokens.WithScopes("documents:write"));

        return await client.SendAsync(request);
    }

    [Test]
    [Property("Requisito", "004/FR-001")]
    [Property("Requisito", "004/FR-002")]
    public async Task Cada_evento_sai_uma_vez_com_as_propriedades_e_so_os_cinco_campos_e_so_entao_fica_enviado()
    {
        using var api = new ApiFactory(_database.ConnectionString);
        using var client = api.CreateClient();
        foreach (var xml in new[] { new NfeSample().Build(), new CteSample().Build(), new NfseSample().Build() })
        {
            (await UploadAsync(client, xml)).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        var prefix = WorkerTestHost.NewPrefix();
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, prefix);
        await probe.DeclareProbeAsync();
        await using var worker = await WorkerTestHost.StartAsync(_database.ConnectionString, prefix);

        await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.ProbeQueue) == 3);
        await OutboxTestData.EventuallyAsync(async () => await OutboxTestData.CountAsync(_database.ConnectionString, "sent_at IS NULL") == 0);

        var ids = await OutboxIdsAsync();
        var messages = await probe.PeekAsync(probe.ProbeQueue);
        messages.Select(m => m.MessageId).Should().BeEquivalentTo(ids.Select(id => id.ToString()));
        foreach (var message in messages)
        {
            message.Type.Should().Be("DocumentReceived");
            message.Persistent.Should().BeTrue();
            using var body = JsonDocument.Parse(message.Body);
            body.RootElement.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(EventFields);
        }
    }

    [Test]
    [Property("Requisito", "004/FR-002")]
    public async Task Evento_sem_fila_ligada_continua_pendente_e_sai_quando_a_fila_volta()
    {
        await using var worker = await WorkerTestHost.StartAsync(_database.ConnectionString);
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, worker.Prefix);
        await probe.WaitForQueueAsync(probe.SummaryQueue);
        await probe.UnbindSummaryAsync();

        var id = await OutboxTestData.InsertAsync(_database.ConnectionString);
        await Task.Delay(TimeSpan.FromSeconds(1.5));

        (await OutboxTestData.CountAsync(_database.ConnectionString, $"id = '{id}' AND sent_at IS NULL")).Should().Be(1);

        await probe.BindSummaryAsync();

        await OutboxTestData.EventuallyAsync(async () => await OutboxTestData.CountAsync(_database.ConnectionString, $"id = '{id}' AND sent_at IS NOT NULL") == 1);
    }

    [Test]
    [Property("Requisito", "004/FR-005")]
    public async Task A_api_sem_broker_nem_worker_aceita_o_envio_e_o_evento_fica_pendente()
    {
        using var api = new ApiFactory(_database.ConnectionString);
        using var client = api.CreateClient();

        var response = await UploadAsync(client, new NfeSample().Build());

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await OutboxTestData.CountAsync(_database.ConnectionString, "sent_at IS NULL")).Should().Be(1);
    }

    private async Task<List<Guid>> OutboxIdsAsync()
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT id FROM outbox_messages", connection);
        var ids = new List<Guid>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetGuid(0));
        }

        return ids;
    }
}
