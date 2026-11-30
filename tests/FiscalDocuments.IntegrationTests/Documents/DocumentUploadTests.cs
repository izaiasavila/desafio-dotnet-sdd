using System.Globalization;
using System.Net;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class DocumentUploadTests : DocumentsApiTestBase
{
    [SetUp]
    public Task CleanAsync() => ClearAsync();

    [Test]
    [Property("Requisito", "002/FR-001")]
    [Property("Requisito", "002/FR-004")]
    [Property("Requisito", "002/SC-001")]
    public async Task Documento_novo_responde_201_com_location_e_corpo_dos_tres_tipos()
    {
        var samples = new (string Xml, string Type, string Key)[]
        {
            (new NfeSample().Build(), "Nfe", new NfeSample().Key),
            (new CteSample().Build(), "Cte", new CteSample().Key),
            (new NfseSample().Build(), "Nfse", new NfseSample().Key),
        };

        foreach (var (xml, type, key) in samples)
        {
            var response = await UploadAsync(xml);
            var body = await JsonAsync(response);

            response.StatusCode.Should().Be(HttpStatusCode.Created, type);
            body.GetProperty("type").GetString().Should().Be(type);
            body.GetProperty("accessKey").GetString().Should().Be(key);
            body.GetProperty("created").GetBoolean().Should().BeTrue();
            response.Headers.Location!.OriginalString.Should().Be($"/api/documents/{body.GetProperty("id").GetGuid()}");
        }

        (await CountAsync("documents")).Should().Be(3);
        (await CountAsync("document_contents")).Should().Be(3);
    }

    [Test]
    [Property("Requisito", "002/FR-005")]
    [Property("Requisito", "002/SC-001")]
    public async Task Reenvio_do_mesmo_arquivo_responde_200_com_o_mesmo_id_e_nao_grava_de_novo()
    {
        var xml = new NfeSample().Build();
        var first = await JsonAsync(await UploadAsync(xml));

        var second = await UploadAsync(xml);
        var body = await JsonAsync(second);

        second.StatusCode.Should().Be(HttpStatusCode.OK);
        second.Headers.Location.Should().BeNull();
        body.GetProperty("id").GetGuid().Should().Be(first.GetProperty("id").GetGuid());
        body.GetProperty("created").GetBoolean().Should().BeFalse();
        (await CountAsync("documents")).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "002/FR-006")]
    public async Task Mesma_chave_com_conteudo_diferente_responde_409_e_mantem_o_original()
    {
        var sample = new NfeSample();
        await UploadAsync(sample.Build());

        var response = await UploadAsync(sample.Build().Replace("Empresa Exemplo", "Outra Empresa", StringComparison.Ordinal));
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        body.GetProperty("code").GetString().Should().Be("documento.conteudo_diferente");
        (await CountAsync("documents")).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "002/FR-002")]
    public async Task Sem_token_responde_401_e_nada_e_gravado()
    {
        var response = await SendAsync(Multipart(new NfeSample().Build()), token: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await CountAsync("documents")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "002/FR-003")]
    public async Task Sem_o_escopo_de_escrita_responde_403_e_nada_e_gravado()
    {
        var response = await UploadAsync(new NfeSample().Build(), TestTokens.WithScopes("documents:read", "documents:delete", "documents:xml"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await CountAsync("documents")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "002/FR-020")]
    public async Task As_colunas_gravadas_batem_com_o_xml()
    {
        var sample = new NfeSample { Issuer = SampleData.IssuerCpf, Number = "4567", Series = "12", Total = "1234.50", IssuedAt = "2026-05-10T23:30:00-03:00" };

        await UploadAsync(sample.Build());

        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "SELECT type, number, series, issuer_uf, total_amount, status, issue_date, issued_at, issuer_document, access_key FROM documents", connection);
        await using var reader = await command.ExecuteReaderAsync();
        (await reader.ReadAsync()).Should().BeTrue();

        reader.GetString(0).Should().Be("Nfe");
        reader.GetString(1).Should().Be("4567");
        reader.GetString(2).Should().Be("12");
        reader.GetString(3).Should().Be("PE");
        reader.GetDecimal(4).Should().Be(1234.50m);
        reader.GetString(5).Should().Be("Received");
        reader.GetFieldValue<DateOnly>(6).Should().Be(new DateOnly(2026, 5, 10));
        reader.GetFieldValue<DateTimeOffset>(7).Should().Be(DateTimeOffset.Parse("2026-05-11T02:30:00Z", CultureInfo.InvariantCulture));
        reader.GetString(8).Should().Be("***.456.789-**").And.NotContain(SampleData.IssuerCpf);
        reader.GetString(9).Should().NotContain(SampleData.IssuerCpf).And.Contain("*");
    }
}
