using System.Net;
using System.Text.Json;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class DocumentDetailTests : DocumentsApiTestBase
{
    private async Task<Guid> UploadOkAsync(string xml)
    {
        var response = await UploadAsync(xml);
        response.IsSuccessStatusCode.Should().BeTrue();

        return (await JsonAsync(response)).GetProperty("id").GetGuid();
    }

    [Test]
    [Property("Requisito", "003/FR-008")]
    [Property("Requisito", "003/FR-026")]
    public async Task Documento_existente_responde_200_com_os_dados_o_etag_forte_e_cache_privado()
    {
        var sample = new NfeSample { Number = "4001" };
        var id = await UploadOkAsync(sample.Build());

        var response = await GetAsync($"/api/documents/{id}", ReadToken);
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.ETag.Should().NotBeNull();
        response.Headers.ETag!.IsWeak.Should().BeFalse();
        response.Headers.ETag.Tag.Should().MatchRegex("^\"[0-9]+\"$");
        response.Headers.CacheControl!.Private.Should().BeTrue();
        body.GetProperty("id").GetGuid().Should().Be(id);
        body.GetProperty("type").GetString().Should().Be("Nfe");
        body.GetProperty("accessKey").GetString().Should().Be(sample.Key);
        body.GetProperty("number").GetString().Should().Be("4001");
        body.GetProperty("issuerUf").GetString().Should().Be("PE");
        body.GetProperty("totalAmount").GetDecimal().Should().Be(1500.00m);
        body.GetProperty("status").GetString().Should().Be("Received");
        body.GetProperty("updatedAt").ValueKind.Should().Be(JsonValueKind.Null);
        body.TryGetProperty("version", out _).Should().BeFalse("a versão sai só no cabeçalho");
    }

    [Test]
    [Property("Requisito", "003/FR-007")]
    public async Task O_cpf_e_a_chave_com_cpf_saem_mascarados()
    {
        var sample = new NfeSample { Number = "4002", Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf };
        var id = await UploadOkAsync(sample.Build());

        var response = await GetAsync($"/api/documents/{id}", ReadToken);
        var text = await response.Content.ReadAsStringAsync();
        using var body = JsonDocument.Parse(text);

        body.RootElement.GetProperty("issuerDocument").GetString().Should().Be("***.456.789-**");
        body.RootElement.GetProperty("recipientDocument").GetString().Should().Be("***.654.321-**");
        text.Should().NotContain(SampleData.IssuerCpf).And.NotContain(SampleData.PersonCpf).And.NotContain(sample.Key);
    }

    [Test]
    [Property("Requisito", "003/FR-008")]
    public async Task Cada_tipo_tem_detalhe()
    {
        foreach (var xml in new[] { new CteSample { Number = "4003" }.Build(), new NfseSample { Number = "4003" }.Build() })
        {
            var id = await UploadOkAsync(xml);

            (await GetAsync($"/api/documents/{id}", ReadToken)).StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }

    [Test]
    [Property("Requisito", "003/FR-008")]
    public async Task Identificador_inexistente_ou_invalido_responde_404()
    {
        var unknown = await GetAsync($"/api/documents/{Guid.NewGuid()}", ReadToken);
        var invalid = await GetAsync("/api/documents/nao-e-um-guid", ReadToken);

        unknown.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await JsonAsync(unknown)).GetProperty("code").GetString().Should().Be("documento.nao_encontrado");
        invalid.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    [Property("Requisito", "003/FR-008")]
    public async Task Documento_excluido_responde_410()
    {
        var id = await UploadOkAsync(new NfeSample { Number = "4004" }.Build());
        await ExecuteAsync("UPDATE documents SET deleted_at = now() WHERE id = @id", ("id", id));

        var response = await GetAsync($"/api/documents/{id}", ReadToken);

        response.StatusCode.Should().Be(HttpStatusCode.Gone);
        (await JsonAsync(response)).GetProperty("code").GetString().Should().Be("documento.excluido");
    }

    [Test]
    [Property("Requisito", "003/FR-023")]
    public async Task O_location_do_201_do_envio_leva_a_um_detalhe_que_responde_200()
    {
        var upload = await UploadAsync(new NfeSample { Number = "4005" }.Build());

        var response = await GetAsync(upload.Headers.Location!.OriginalString, ReadToken);

        upload.StatusCode.Should().Be(HttpStatusCode.Created);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
