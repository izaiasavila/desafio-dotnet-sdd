using System.Net;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class DocumentDeleteTests : DocumentsApiTestBase
{
    private int _next = 8000;

    private async Task<(Guid Id, string ETag, NfeSample Sample)> NewDocumentAsync()
    {
        var sample = new NfeSample { Number = (++_next).ToString(System.Globalization.CultureInfo.InvariantCulture) };
        var upload = await UploadAsync(sample.Build());
        var id = (await JsonAsync(upload)).GetProperty("id").GetGuid();

        return (id, ETagOf(await GetAsync($"/api/documents/{id}"))!, sample);
    }

    [Test]
    [Property("Requisito", "003/FR-015")]
    [Property("Requisito", "003/FR-019")]
    public async Task Exclusao_responde_204_grava_a_data_e_mantem_a_linha_o_xml_cifrado_e_o_status()
    {
        var (id, etag, _) = await NewDocumentAsync();
        await PatchAsync(id, "Reviewed", etag);
        var before = await ScalarAsync<string>("SELECT concat_ws('|', status, updated_at) FROM documents WHERE id = @id", ("id", id));

        var response = await DeleteAsync(id);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ScalarAsync<bool>("SELECT deleted_at IS NOT NULL FROM documents WHERE id = @id", ("id", id))).Should().BeTrue();
        (await ScalarAsync<long>("SELECT count(*) FROM document_contents WHERE document_id = @id", ("id", id))).Should().Be(1);
        (await ScalarAsync<string>("SELECT concat_ws('|', status, updated_at) FROM documents WHERE id = @id", ("id", id))).Should().Be(before);
    }

    [Test]
    [Property("Requisito", "003/FR-015")]
    public async Task Excluir_de_novo_responde_204_mesmo_com_versao_antiga_e_nao_muda_a_data()
    {
        var (id, etag, _) = await NewDocumentAsync();
        await DeleteAsync(id);
        var first = await ScalarAsync<string>("SELECT deleted_at::text FROM documents WHERE id = @id", ("id", id));

        var again = await DeleteAsync(id, ifMatch: etag);

        again.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ScalarAsync<string>("SELECT deleted_at::text FROM documents WHERE id = @id", ("id", id))).Should().Be(first);
    }

    [Test]
    [Property("Requisito", "003/FR-015")]
    public async Task Inexistente_responde_404()
    {
        var response = await DeleteAsync(Guid.NewGuid());

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await JsonAsync(response)).GetProperty("code").GetString().Should().Be("documento.nao_encontrado");
    }

    [Test]
    [Property("Requisito", "003/FR-016")]
    public async Task Com_versao_antiga_responde_412_e_com_a_versao_atual_exclui()
    {
        var (id, etag, _) = await NewDocumentAsync();
        var patched = await PatchAsync(id, "Reviewed", etag);
        var current = ETagOf(patched)!;

        var stale = await DeleteAsync(id, ifMatch: etag);
        var garbage = await DeleteAsync(id, ifMatch: "*");

        stale.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
        garbage.StatusCode.Should().Be(HttpStatusCode.PreconditionFailed);
        (await JsonAsync(stale)).GetProperty("code").GetString().Should().Be("documento.versao_desatualizada");
        (await ScalarAsync<bool>("SELECT deleted_at IS NULL FROM documents WHERE id = @id", ("id", id))).Should().BeTrue();
        (await DeleteAsync(id, ifMatch: current)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Test]
    [Property("Requisito", "003/FR-018")]
    [Property("Requisito", "003/SC-006")]
    public async Task Depois_da_exclusao_nada_aparece_e_o_reenvio_responde_409_e_o_documento_segue_excluido()
    {
        var (id, etag, sample) = await NewDocumentAsync();
        await DeleteAsync(id);

        (await GetAsync($"/api/documents/{id}")).StatusCode.Should().Be(HttpStatusCode.Gone);
        (await GetAsync($"/api/documents/{id}/xml")).StatusCode.Should().Be(HttpStatusCode.Gone);
        (await PatchAsync(id, "Reviewed", etag)).StatusCode.Should().Be(HttpStatusCode.Gone);
        var list = await JsonAsync(await GetAsync($"/api/documents?accessKey={sample.Key}"));
        list.GetProperty("items").GetArrayLength().Should().Be(0);

        var same = await UploadAsync(sample.Build());
        var other = await UploadAsync(sample.Build().Replace("Empresa Exemplo", "Outra Empresa", StringComparison.Ordinal));

        same.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await JsonAsync(same)).GetProperty("code").GetString().Should().Be("documento.excluido");
        other.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ScalarAsync<bool>("SELECT deleted_at IS NOT NULL FROM documents WHERE id = @id", ("id", id))).Should().BeTrue();
        (await ScalarAsync<long>("SELECT count(*) FROM documents WHERE number = @n AND type = 'Nfe'", ("n", sample.Number))).Should().Be(1);
    }
}
