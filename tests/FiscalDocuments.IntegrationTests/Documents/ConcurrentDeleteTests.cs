using System.Net;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class ConcurrentDeleteTests : DocumentsApiTestBase
{
    [Test]
    [Property("Requisito", "003/FR-017")]
    [Property("Requisito", "003/SC-005")]
    public async Task Alteracao_e_exclusao_simultaneas_deixam_o_documento_excluido_e_consistente()
    {
        for (var repetition = 1; repetition <= 20; repetition++)
        {
            var number = (9000 + repetition).ToString(System.Globalization.CultureInfo.InvariantCulture);
            var id = (await JsonAsync(await UploadAsync(new NfeSample { Number = number }.Build()))).GetProperty("id").GetGuid();
            var etag = ETagOf(await GetAsync($"/api/documents/{id}"))!;

            var results = await Task.WhenAll(
                Task.Run(() => PatchAsync(id, "Reviewed", etag)),
                Task.Run(() => DeleteAsync(id)));

            var patch = results[0].StatusCode;
            results[1].StatusCode.Should().Be(HttpStatusCode.NoContent, $"repetição {repetition}");
            patch.Should().BeOneOf([HttpStatusCode.OK, HttpStatusCode.PreconditionFailed, HttpStatusCode.Gone], $"repetição {repetition}");
            (await ScalarAsync<bool>("SELECT deleted_at IS NOT NULL FROM documents WHERE id = @id", ("id", id))).Should().BeTrue($"repetição {repetition}");
            (await ScalarAsync<string>("SELECT status FROM documents WHERE id = @id", ("id", id)))
                .Should().Be(patch == HttpStatusCode.OK ? "Reviewed" : "Received", $"repetição {repetition}");
        }
    }

    [Test]
    [Property("Requisito", "003/FR-017")]
    public async Task A_exclusao_sem_if_match_nao_desfaz_o_status_gravado_antes()
    {
        var id = (await JsonAsync(await UploadAsync(new NfeSample { Number = "9100" }.Build()))).GetProperty("id").GetGuid();
        var etag = ETagOf(await GetAsync($"/api/documents/{id}"))!;
        (await PatchAsync(id, "Reviewed", etag)).StatusCode.Should().Be(HttpStatusCode.OK);

        (await DeleteAsync(id)).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await ScalarAsync<string>("SELECT status FROM documents WHERE id = @id", ("id", id))).Should().Be("Reviewed");
    }
}
