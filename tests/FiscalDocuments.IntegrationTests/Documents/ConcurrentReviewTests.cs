using System.Net;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class ConcurrentReviewTests : DocumentsApiTestBase
{
    [Test]
    [Property("Requisito", "003/FR-014")]
    [Property("Requisito", "003/SC-004")]
    public async Task Dois_pedidos_da_mesma_versao_dao_um_200_e_um_412_e_uma_so_alteracao()
    {
        for (var repetition = 1; repetition <= 20; repetition++)
        {
            var xml = new NfeSample { Number = (7000 + repetition).ToString(System.Globalization.CultureInfo.InvariantCulture) }.Build();
            var id = (await JsonAsync(await UploadAsync(xml))).GetProperty("id").GetGuid();
            var etag = ETagOf(await GetAsync($"/api/documents/{id}"))!;

            var results = await Task.WhenAll(
                Task.Run(() => PatchAsync(id, "Reviewed", etag)),
                Task.Run(() => PatchAsync(id, "Reviewed", etag)),
                Task.Run(() => UploadAsync(xml)));

            var statuses = results.Take(2).Select(r => r.StatusCode).OrderBy(s => (int)s).ToList();
            statuses.Should().Equal([HttpStatusCode.OK, HttpStatusCode.PreconditionFailed], $"repetição {repetition}");
            results[2].StatusCode.Should().Be(HttpStatusCode.OK, $"o reenvio da repetição {repetition} não altera o documento");
            (await ScalarAsync<string>("SELECT status FROM documents WHERE id = @id", ("id", id))).Should().Be("Reviewed");
            (await ScalarAsync<long>("SELECT count(*) FROM documents WHERE number = @n AND type = 'Nfe'", ("n", (7000 + repetition).ToString(System.Globalization.CultureInfo.InvariantCulture)))).Should().Be(1);
        }
    }
}
