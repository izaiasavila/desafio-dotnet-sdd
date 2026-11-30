using System.Net;
using System.Text.Json;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.IntegrationTests.Probes;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.OpenApi;

public sealed class OpenApiTests : ApiTestBase
{
    protected override void ConfigureServices(IServiceCollection services) => ProbeSetup.Register(services);

    [Test]
    [Property("Requisito", "001/FR-011")]
    public async Task Em_desenvolvimento_a_descricao_responde_sem_token_declara_o_bearer_e_lista_os_endpoints()
    {
        var response = await Client.SendAsync(Get("/openapi/v1.json"));
        var body = await response.Content.ReadAsStringAsync();
        var document = JsonDocument.Parse(body).RootElement;

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        document.GetProperty("openapi").GetString().Should().StartWith("3.");
        document.GetProperty("paths").TryGetProperty("/api/probe/read", out _).Should().BeTrue();
        document.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer")
            .GetProperty("scheme").GetString().Should().Be("bearer");
    }

    [Test]
    [Property("Requisito", "001/FR-011")]
    public async Task Em_desenvolvimento_a_tela_de_navegacao_responde_sem_token()
    {
        var response = await Client.SendAsync(Get("/scalar"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("text/html");
    }

    [TestCase("/openapi/v1.json")]
    [TestCase("/scalar")]
    [Property("Requisito", "001/FR-011")]
    public async Task Fora_do_desenvolvimento_a_descricao_e_a_tela_nao_existem(string path)
    {
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(
            database.ConnectionString,
            "Production",
            new Dictionary<string, string?> { ["Authentication:Schemes:Bearer:Authority"] = "https://identidade.exemplo" },
            services => ProbeSetup.Register(services));
        using var client = factory.CreateClient();

        var response = await client.SendAsync(Get(path));

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
    }
}
