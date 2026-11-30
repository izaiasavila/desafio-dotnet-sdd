using System.Net;
using System.Text.Json;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class DocumentReviewTests : DocumentsApiTestBase
{
    private int _next = 6000;

    private async Task<(Guid Id, string ETag)> NewDocumentAsync()
    {
        var number = (++_next).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var upload = await UploadAsync(new NfeSample { Number = number }.Build());
        var id = (await JsonAsync(upload)).GetProperty("id").GetGuid();
        var detail = await GetAsync($"/api/documents/{id}");

        return (id, ETagOf(detail)!);
    }

    private Task<string> FiscalFieldsAsync(Guid id) => ScalarAsync<string>(
        "SELECT concat_ws('|', type, access_key, number, series, issued_at, issue_date, issuer_document, issuer_uf, recipient_document, total_amount, content_sha256) FROM documents WHERE id = @id",
        ("id", id));

    private Task<string> StatusAsync(Guid id) => ScalarAsync<string>("SELECT status FROM documents WHERE id = @id", ("id", id));

    [Test]
    [Property("Requisito", "003/FR-011")]
    [Property("Requisito", "003/FR-013")]
    [Property("Requisito", "003/FR-019")]
    public async Task Alteracao_valida_responde_200_com_etag_novo_e_data_de_alteracao_sem_mexer_nos_dados_fiscais()
    {
        var (id, etag) = await NewDocumentAsync();
        var before = await FiscalFieldsAsync(id);

        var response = await PatchAsync(id, "Reviewed", etag);
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        ETagOf(response).Should().NotBeNull().And.NotBe(etag);
        body.GetProperty("status").GetString().Should().Be("Reviewed");
        body.GetProperty("updatedAt").ValueKind.Should().Be(JsonValueKind.String);
        (await FiscalFieldsAsync(id)).Should().Be(before);
        (await ScalarAsync<bool>("SELECT updated_at IS NOT NULL FROM documents WHERE id = @id", ("id", id))).Should().BeTrue();
        ETagOf(await GetAsync($"/api/documents/{id}")).Should().Be(ETagOf(response));
    }

    [Test]
    [Property("Requisito", "003/FR-013")]
    public async Task Sem_if_match_responde_428_e_nada_muda()
    {
        var (id, _) = await NewDocumentAsync();

        var response = await PatchAsync(id, "Reviewed", ifMatch: null);

        response.StatusCode.Should().Be((HttpStatusCode)428);
        (await JsonAsync(response)).GetProperty("code").GetString().Should().Be("documento.versao_obrigatoria");
        (await StatusAsync(id)).Should().Be("Received");
    }

    [Test]
    [Property("Requisito", "003/FR-013")]
    public async Task Versao_antiga_asterisco_valor_fraco_e_valor_ilegivel_respondem_412_e_nada_muda()
    {
        var (id, etag) = await NewDocumentAsync();
        var stale = etag.Trim('"');
        await PatchAsync(id, "Reviewed", etag);
        var (other, otherEtag) = await NewDocumentAsync();

        foreach (var ifMatch in new[] { etag, "*", "W/" + otherEtag, "abc", "\"abc\"", "\"1\", \"2\"" })
        {
            var response = await PatchAsync(other, "Reviewed", ifMatch);

            response.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed, ifMatch);
            (await JsonAsync(response)).GetProperty("code").GetString().Should().Be("documento.versao_desatualizada");
        }

        (await StatusAsync(other)).Should().Be("Received");
        stale.Should().NotBeEmpty();
    }

    [Test]
    [Property("Requisito", "003/FR-011")]
    public async Task Repetir_o_status_ou_pedir_received_responde_422()
    {
        var (id, etag) = await NewDocumentAsync();
        var first = await PatchAsync(id, "Reviewed", etag);
        var newEtag = ETagOf(first)!;

        var repeat = await PatchAsync(id, "Reviewed", newEtag);
        var back = await PatchAsync(id, "Received", newEtag);

        repeat.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await JsonAsync(repeat)).GetProperty("code").GetString().Should().Be("documento.transicao_invalida");
        back.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await StatusAsync(id)).Should().Be("Reviewed");
    }

    [TestCase("{\"status\":\"Reviewed\",\"number\":\"9\"}")]
    [TestCase("{\"status\":\"Reviewed\",\"status\":\"Reviewed\"}")]
    [TestCase("{\"status\":\"Foo\"}")]
    [TestCase("{\"status\":1}")]
    [TestCase("{\"status\":null}")]
    [TestCase("{}")]
    [TestCase("[]")]
    [TestCase("isto não é json")]
    [TestCase("")]
    [Property("Requisito", "003/FR-012")]
    public async Task Corpo_ilegivel_com_campo_a_mais_ou_status_desconhecido_responde_400_e_os_dados_ficam_intactos(string body)
    {
        var (id, etag) = await NewDocumentAsync();
        var before = await FiscalFieldsAsync(id);

        var response = await PatchRawAsync(id, body, etag);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await JsonAsync(response)).GetProperty("code").GetString().Should().Be("documento.corpo_invalido");
        (await FiscalFieldsAsync(id)).Should().Be(before);
        (await StatusAsync(id)).Should().Be("Received");
    }

    [Test]
    [Property("Requisito", "003/FR-013")]
    public async Task Inexistente_responde_404_e_excluido_responde_410_mesmo_com_versao_antiga()
    {
        var (id, etag) = await NewDocumentAsync();

        (await PatchAsync(Guid.NewGuid(), "Reviewed", etag)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        await ExecuteAsync("UPDATE documents SET deleted_at = now() WHERE id = @id", ("id", id));

        (await PatchAsync(id, "Reviewed", etag)).StatusCode.Should().Be(HttpStatusCode.Gone);
        (await PatchAsync(id, "Reviewed", "\"1\"")).StatusCode.Should().Be(HttpStatusCode.Gone);
    }
}
