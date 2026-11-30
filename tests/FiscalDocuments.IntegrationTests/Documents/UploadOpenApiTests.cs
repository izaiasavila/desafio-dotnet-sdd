using System.Text.Json;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class UploadOpenApiTests : DocumentsApiTestBase
{
    private async Task<JsonElement> UploadAsync()
    {
        var response = await Client.GetAsync("/openapi/v1.json");

        return (await JsonAsync(response)).GetProperty("paths").GetProperty("/api/documents").GetProperty("post");
    }

    [Test]
    [Property("Requisito", "005/FR-015")]
    [Property("Requisito", "005/SC-004")]
    public async Task O_envio_declara_o_arquivo_multipart_obrigatorio_e_binario()
    {
        var operation = await UploadAsync();
        var content = operation.GetProperty("requestBody").GetProperty("content");

        operation.GetProperty("requestBody").TryGetProperty("required", out var required).Should().BeTrue();
        required.GetBoolean().Should().BeTrue();
        content.TryGetProperty("multipart/form-data", out var multipart).Should().BeTrue();

        var schema = multipart.GetProperty("schema");
        schema.GetProperty("properties").GetProperty("file").GetProperty("format").GetString().Should().Be("binary");
        schema.GetProperty("required").EnumerateArray().Select(item => item.GetString()).Should().Contain("file");
    }

    [Test]
    [Property("Requisito", "005/FR-015")]
    public async Task O_envio_declara_as_dez_respostas_e_os_cabecalhos_do_contrato()
    {
        var responses = (await UploadAsync()).GetProperty("responses");

        foreach (var status in new[] { "200", "201", "400", "401", "403", "409", "413", "415", "422", "429" })
        {
            responses.TryGetProperty(status, out _).Should().BeTrue($"a resposta {status} faz parte do contrato do envio");
        }

        responses.GetProperty("201").GetProperty("headers").TryGetProperty("Location", out _).Should().BeTrue();
        responses.GetProperty("429").GetProperty("headers").TryGetProperty("Retry-After", out _).Should().BeTrue();
        responses.GetProperty("201").GetProperty("content").GetProperty("application/json").GetProperty("schema")
            .GetProperty("$ref").GetString().Should().EndWith("/ReceiveDocumentBody");

        var document = await JsonAsync(await Client.GetAsync("/openapi/v1.json"));
        var properties = document.GetProperty("components").GetProperty("schemas").GetProperty("ReceiveDocumentBody").GetProperty("properties");
        properties.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo(["id", "type", "accessKey", "created"]);
    }
}
