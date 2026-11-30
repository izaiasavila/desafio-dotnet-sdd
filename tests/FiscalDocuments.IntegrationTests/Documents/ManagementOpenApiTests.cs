using System.Text.Json;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class ManagementOpenApiTests : DocumentsApiTestBase
{
    private async Task<JsonElement> PathsAsync()
    {
        var response = await Client.GetAsync("/openapi/v1.json");

        return (await JsonAsync(response)).GetProperty("paths");
    }

    private static IEnumerable<string> Parameters(JsonElement operation, string location) =>
        operation.TryGetProperty("parameters", out var parameters)
            ? parameters.EnumerateArray().Where(p => p.GetProperty("in").GetString() == location).Select(p => p.GetProperty("name").GetString()!)
            : [];

    [Test]
    [Property("Requisito", "003/FR-025")]
    public async Task O_documento_traz_as_cinco_operacoes_com_os_filtros_e_os_cabecalhos()
    {
        var paths = await PathsAsync();
        var collection = paths.GetProperty("/api/documents");
        var item = paths.GetProperty("/api/documents/{id}");
        var xml = paths.GetProperty("/api/documents/{id}/xml");

        collection.TryGetProperty("get", out var list).Should().BeTrue();
        collection.TryGetProperty("post", out _).Should().BeTrue();
        item.TryGetProperty("get", out var detail).Should().BeTrue();
        item.TryGetProperty("patch", out var patch).Should().BeTrue();
        item.TryGetProperty("delete", out var delete).Should().BeTrue();
        xml.TryGetProperty("get", out _).Should().BeTrue();

        Parameters(list, "query").Should().Contain(["page", "pageSize", "type", "issuerUf", "issueDateFrom", "issueDateTo", "issuer", "recipient", "accessKey"]);
        Parameters(patch, "header").Should().Contain("If-Match");
        Parameters(delete, "header").Should().Contain("If-Match");
        detail.GetProperty("responses").GetProperty("200").GetProperty("headers").TryGetProperty("ETag", out _).Should().BeTrue();
        patch.GetProperty("responses").GetProperty("200").GetProperty("headers").TryGetProperty("ETag", out _).Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "003/FR-025")]
    public async Task Cada_operacao_documenta_os_codigos_de_resposta_do_contrato()
    {
        var paths = await PathsAsync();
        var collection = paths.GetProperty("/api/documents");
        var item = paths.GetProperty("/api/documents/{id}");
        var xml = paths.GetProperty("/api/documents/{id}/xml");

        Codes(collection.GetProperty("get")).Should().Contain(["200", "400"]);
        Codes(item.GetProperty("get")).Should().Contain(["200", "404", "410"]);
        Codes(xml.GetProperty("get")).Should().Contain(["200", "404", "410", "500"]);
        Codes(item.GetProperty("patch")).Should().Contain(["200", "400", "404", "410", "412", "422", "428"]);
        Codes(item.GetProperty("delete")).Should().Contain(["204", "404", "412"]);
    }

    private static IEnumerable<string> Codes(JsonElement operation) =>
        operation.GetProperty("responses").EnumerateObject().Select(r => r.Name);
}
