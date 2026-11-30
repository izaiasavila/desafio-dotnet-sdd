using System.Net;
using System.Text.Json;
using FiscalDocuments.Api.Authentication;
using FiscalDocuments.Application.Results;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.IntegrationTests.Probes;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.Errors;

public sealed class ErrorFormatTests : ApiTestBase
{
    private const string ProblemJson = "application/problem+json";

    protected override void ConfigureServices(IServiceCollection services) => ProbeSetup.Register(services);

    private static string ReadToken => TestTokens.WithScopes(Scopes.Read);

    private async Task<(HttpResponseMessage Response, JsonElement Body, string Raw)> SendAsync(string url, string? token)
    {
        var response = await Client.SendAsync(Get(url, token));
        var raw = await response.Content.ReadAsStringAsync();
        var body = JsonDocument.Parse(raw).RootElement.Clone();

        return (response, body, raw);
    }

    [TestCase(ErrorType.Validation, HttpStatusCode.BadRequest)]
    [TestCase(ErrorType.NotFound, HttpStatusCode.NotFound)]
    [TestCase(ErrorType.Conflict, HttpStatusCode.Conflict)]
    [TestCase(ErrorType.Gone, HttpStatusCode.Gone)]
    [TestCase(ErrorType.PreconditionFailed, HttpStatusCode.PreconditionFailed)]
    [TestCase(ErrorType.Unprocessable, HttpStatusCode.UnprocessableEntity)]
    [TestCase(ErrorType.PreconditionRequired, HttpStatusCode.PreconditionRequired)]
    [TestCase(ErrorType.TooManyRequests, HttpStatusCode.TooManyRequests)]
    [Property("Requisito", "001/FR-006")]
    [Property("Requisito", "001/FR-008")]
    [Property("Requisito", "001/SC-003")]
    public async Task Cada_tipo_de_erro_chega_no_status_do_mapeamento_em_ProblemDetails(
        ErrorType type, HttpStatusCode expected)
    {
        var (response, body, _) = await SendAsync($"/api/probe/error/{type}", ReadToken);

        response.StatusCode.Should().Be(expected);
        response.Content.Headers.ContentType!.MediaType.Should().Be(ProblemJson);
        body.GetProperty("status").GetInt32().Should().Be((int)expected);
        body.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
        body.GetProperty("title").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    [Property("Requisito", "001/FR-006")]
    [Property("Requisito", "001/FR-008")]
    public async Task Erro_esperado_traz_o_codigo_e_o_erro_do_framework_nao()
    {
        var expected = await SendAsync("/api/probe/error/Conflict", ReadToken);
        var framework = await SendAsync("/api/probe/read", token: null);

        expected.Body.GetProperty("code").GetString().Should().Be("prova.Conflict");
        framework.Body.TryGetProperty("code", out _).Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "001/FR-006")]
    public async Task Erro_de_campo_traz_errors_por_campo()
    {
        var (_, body, _) = await SendAsync("/api/probe/error/Validation", ReadToken);

        body.GetProperty("errors").GetProperty("pageSize")[0].GetString()
            .Should().Be("Deve estar entre 1 e 100.");
    }

    [Test]
    [Property("Requisito", "001/FR-006")]
    [Property("Requisito", "001/SC-003")]
    public async Task Os_erros_do_framework_401_403_e_404_tambem_chegam_em_ProblemDetails()
    {
        var unauthorized = await SendAsync("/api/probe/read", token: null);
        var forbidden = await SendAsync("/api/probe/read", TestTokens.WithoutScopes());
        var notFound = await SendAsync("/rota-que-nao-existe", token: null);

        foreach (var (response, body, _) in new[] { unauthorized, forbidden, notFound })
        {
            response.Content.Headers.ContentType!.MediaType.Should().Be(ProblemJson);
            body.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
        }

        unauthorized.Response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        forbidden.Response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        notFound.Response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    [Property("Requisito", "001/FR-006")]
    [Property("Requisito", "001/FR-007")]
    [Property("Requisito", "001/SC-003")]
    public async Task Falha_inesperada_responde_500_sem_detalhe_interno()
    {
        var (response, body, raw) = await SendAsync("/api/probe/crash", ReadToken);

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType!.MediaType.Should().Be(ProblemJson);
        body.GetProperty("traceId").GetString().Should().NotBeNullOrWhiteSpace();
        body.TryGetProperty("detail", out _).Should().BeFalse();
        raw.Should().NotContain(ProbeEndpoints.CrashMessage);
        raw.Should().NotContain("InvalidOperationException");
        raw.Should().NotContain("   at ");
    }
}
