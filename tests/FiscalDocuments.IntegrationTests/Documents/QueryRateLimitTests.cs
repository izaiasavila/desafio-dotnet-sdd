using System.Net;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class QueryRateLimitTests : DocumentsApiTestBase
{
    protected override IReadOnlyDictionary<string, string?>? Configuration => new Dictionary<string, string?>
    {
        ["RateLimiting:UploadsPerMinute"] = "3",
    };

    [Test]
    [Property("Requisito", "003/FR-024")]
    public async Task Consultas_nao_tem_limite_por_cliente()
    {
        var id = (await JsonAsync(await UploadAsync(new NfeSample { Number = "12001" }.Build()))).GetProperty("id").GetGuid();

        for (var i = 0; i < 10; i++)
        {
            (await GetAsync("/api/documents")).StatusCode.Should().Be(HttpStatusCode.OK);
            (await GetAsync($"/api/documents/{id}")).StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
