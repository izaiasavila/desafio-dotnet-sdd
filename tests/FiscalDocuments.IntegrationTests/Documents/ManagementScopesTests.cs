using System.Net;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class ManagementScopesTests : DocumentsApiTestBase
{
    private int _next = 10_000;

    private static readonly string[] AllScopes = ["documents:read", "documents:write", "documents:delete", "documents:xml"];

    private static readonly string[] Operations = ["list", "detail", "xml", "patch", "delete"];

    private static string ScopeOf(string operation) => operation switch
    {
        "list" or "detail" => "documents:read",
        "xml" => "documents:xml",
        "patch" => "documents:write",
        _ => "documents:delete",
    };

    private async Task<(Guid Id, string ETag)> NewDocumentAsync()
    {
        var number = (++_next).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var id = (await JsonAsync(await UploadAsync(new NfeSample { Number = number }.Build()))).GetProperty("id").GetGuid();

        return (id, ETagOf(await GetAsync($"/api/documents/{id}"))!);
    }

    private Task<HttpResponseMessage> CallAsync(string operation, Guid id, string etag, string? token) => operation switch
    {
        "list" => RequestAsync(HttpMethod.Get, "/api/documents", token, null, null, null),
        "detail" => RequestAsync(HttpMethod.Get, $"/api/documents/{id}", token, null, null, null),
        "xml" => RequestAsync(HttpMethod.Get, $"/api/documents/{id}/xml", token, null, null, null),
        "patch" => RequestAsync(HttpMethod.Patch, $"/api/documents/{id}", token, JsonBody("{\"status\":\"Reviewed\"}"), etag, null),
        _ => RequestAsync(HttpMethod.Delete, $"/api/documents/{id}", token, null, null, null),
    };

    [TestCaseSource(nameof(Operations))]
    [Property("Requisito", "003/FR-022")]
    [Property("Requisito", "003/SC-007")]
    public async Task Sem_token_responde_401_e_nada_e_gravado(string operation)
    {
        var (id, etag) = await NewDocumentAsync();

        var response = await CallAsync(operation, id, etag, token: null);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ScalarAsync<string>("SELECT concat_ws('|', status, deleted_at::text) FROM documents WHERE id = @id", ("id", id))).Should().Be("Received");
    }

    [TestCaseSource(nameof(Operations))]
    [Property("Requisito", "003/FR-001")]
    [Property("Requisito", "003/FR-009")]
    [Property("Requisito", "003/FR-015")]
    [Property("Requisito", "003/FR-022")]
    [Property("Requisito", "003/SC-007")]
    public async Task Token_so_com_outro_escopo_responde_403_sem_gravar_nem_devolver_nada(string operation)
    {
        var (id, etag) = await NewDocumentAsync();
        var other = TestTokens.WithScopes(AllScopes.Where(scope => scope != ScopeOf(operation)).ToArray());

        var response = await CallAsync(operation, id, etag, other);
        var text = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        text.Should().NotContain("nfeProc").And.NotContain(id.ToString());
        (await ScalarAsync<string>("SELECT concat_ws('|', status, deleted_at::text) FROM documents WHERE id = @id", ("id", id))).Should().Be("Received");
    }

    [TestCaseSource(nameof(Operations))]
    [Property("Requisito", "003/FR-022")]
    public async Task Com_o_escopo_certo_a_operacao_responde_normalmente(string operation)
    {
        var (id, etag) = await NewDocumentAsync();
        var token = TestTokens.WithScopes(ScopeOf(operation));
        var expected = operation == "delete" ? HttpStatusCode.NoContent : HttpStatusCode.OK;

        var response = await CallAsync(operation, id, etag, token);

        response.StatusCode.Should().Be(expected);
    }
}
