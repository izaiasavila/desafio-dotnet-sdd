using System.Net;
using System.Text.Json;
using FiscalDocuments.Tests.Shared;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class OutboxEventTests : DocumentsApiTestBase
{
    [SetUp]
    public Task CleanAsync() => ClearAsync();

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    [Test]
    [Property("Requisito", "002/FR-024")]
    [Property("Requisito", "002/FR-025")]
    [Property("Requisito", "002/SC-006")]
    public async Task Um_evento_por_documento_gravado_com_sent_at_nulo_e_os_cinco_campos()
    {
        var sample = new NfeSample { Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf };
        var id = (await JsonAsync(await UploadAsync(sample.Build()))).GetProperty("id").GetGuid();

        (await CountAsync("outbox_messages")).Should().Be(1);
        (await ScalarAsync<string>("SELECT type FROM outbox_messages")).Should().Be("DocumentReceived");
        (await ScalarAsync<bool>("SELECT sent_at IS NULL FROM outbox_messages")).Should().BeTrue();

        var payload = await ScalarAsync<string>("SELECT payload::text FROM outbox_messages");
        using var parsed = JsonDocument.Parse(payload);
        parsed.RootElement.EnumerateObject().Select(p => p.Name)
            .Should().BeEquivalentTo(["documentId", "type", "issueDate", "issuerUf", "totalAmount"]);
        parsed.RootElement.GetProperty("documentId").GetGuid().Should().Be(id);
        payload.Should().NotContain(SampleData.IssuerCpf).And.NotContain(SampleData.PersonCpf).And.NotContain(sample.Key).And.NotContain("Exemplo");
    }

    [Test]
    [Property("Requisito", "002/FR-017")]
    public async Task O_evento_leva_a_data_local_da_emissao_e_nao_a_de_utc()
    {
        await UploadAsync(new NfeSample { IssuedAt = "2026-05-10T23:30:00-03:00" }.Build());

        var payload = await ScalarAsync<string>("SELECT payload::text FROM outbox_messages");
        using var parsed = JsonDocument.Parse(payload);

        parsed.RootElement.GetProperty("issueDate").GetString().Should().Be("2026-05-10");
    }

    [Test]
    [Property("Requisito", "002/FR-025")]
    public async Task Envio_recusado_ou_reenviado_nao_gera_evento()
    {
        var xml = new NfeSample().Build();
        await UploadAsync(xml);
        await UploadAsync(xml);
        await UploadAsync(xml.Replace("Empresa Exemplo", "Outra", StringComparison.Ordinal));
        await UploadAsync("<foo/>");

        (await CountAsync("outbox_messages")).Should().Be(1);
        (await CountAsync("documents")).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "002/FR-008")]
    [Property("Requisito", "002/SC-009")]
    public async Task Falha_ao_gravar_o_evento_nao_deixa_documento_nem_conteudo()
    {
        await ExecuteAsync("ALTER TABLE outbox_messages ADD CONSTRAINT ck_outbox_falha CHECK (false) NOT VALID");

        try
        {
            var response = await UploadAsync(new NfeSample().Build());

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            (await CountAsync("documents")).Should().Be(0);
            (await CountAsync("document_contents")).Should().Be(0);
            (await CountAsync("outbox_messages")).Should().Be(0);
        }
        finally
        {
            await ExecuteAsync("ALTER TABLE outbox_messages DROP CONSTRAINT ck_outbox_falha");
        }
    }
}
