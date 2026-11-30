using System.Net;
using FiscalDocuments.Api.Authentication;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.IntegrationTests.Probes;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.Authentication;

public sealed class AuthenticationTests : ApiTestBase
{
    protected override void ConfigureServices(IServiceCollection services) => ProbeSetup.Register(services);

    [Test]
    [Property("Requisito", "001/FR-001")]
    [Property("Requisito", "001/SC-001")]
    public async Task Sem_token_a_resposta_e_401()
    {
        var response = await Client.SendAsync(Get("/api/probe/read"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.Should().Contain(header => header.Scheme == "Bearer");
    }

    [TestCaseSource(nameof(InvalidTokens))]
    [Property("Requisito", "001/FR-001")]
    [Property("Requisito", "001/SC-001")]
    public async Task Token_invalido_responde_401(string description, Func<string> token)
    {
        var response = await Client.SendAsync(Get("/api/probe/read", token()));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized, description);
    }

    [Test]
    [Property("Requisito", "001/FR-002")]
    [Property("Requisito", "001/SC-001")]
    public async Task Token_valido_sem_o_escopo_exigido_responde_403()
    {
        var withoutScope = await Client.SendAsync(Get("/api/probe/read", TestTokens.WithoutScopes()));
        var otherScope = await Client.SendAsync(Get("/api/probe/read", TestTokens.WithScopes(Scopes.Write)));

        withoutScope.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        otherScope.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    [Property("Requisito", "001/FR-002")]
    public async Task Escopo_parecido_com_o_exigido_nao_vale()
    {
        var response = await Client.SendAsync(
            Get("/api/probe/read", TestTokens.WithScopes("documents:readx", "xdocuments:read")));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    [Property("Requisito", "001/FR-001")]
    [Property("Requisito", "001/SC-001")]
    public async Task Token_valido_com_o_escopo_exigido_e_atendido()
    {
        var response = await Client.SendAsync(Get("/api/probe/read", TestTokens.WithScopes(Scopes.Read)));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    [Property("Requisito", "001/FR-003")]
    public async Task Escopos_em_varias_claims_sao_aceitos()
    {
        var token = TestTokens.WithScopes(Scopes.Read, Scopes.Write);

        var read = await Client.SendAsync(Get("/api/probe/read", token));
        var write = await Client.SendAsync(Get("/api/probe/write", token));

        read.StatusCode.Should().Be(HttpStatusCode.OK);
        write.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    [Property("Requisito", "001/FR-003")]
    public async Task Escopos_num_texto_separado_por_espaco_sao_aceitos()
    {
        var token = TestTokens.WithSpaceSeparatedScopes(Scopes.Read, Scopes.Write);

        var read = await Client.SendAsync(Get("/api/probe/read", token));
        var write = await Client.SendAsync(Get("/api/probe/write", token));

        read.StatusCode.Should().Be(HttpStatusCode.OK);
        write.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    [Property("Requisito", "001/FR-004")]
    public async Task Endpoint_sem_politica_declarada_exige_autenticacao()
    {
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(
            database.ConnectionString,
            configureServices: ProbeSetup.RegisterWithUnscoped);
        using var client = factory.CreateClient();

        var anonymous = await client.SendAsync(Get("/api/probe/unscoped"));
        var authenticated = await client.SendAsync(Get("/api/probe/unscoped", TestTokens.WithoutScopes()));

        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        authenticated.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static IEnumerable<TestCaseData> InvalidTokens()
    {
        yield return new TestCaseData("expirado", (Func<string>)(() => TestTokens.Expired(Scopes.Read)));
        yield return new TestCaseData("outro emissor", (Func<string>)(() => TestTokens.WrongIssuer(Scopes.Read)));
        yield return new TestCaseData("outra audiência", (Func<string>)(() => TestTokens.WrongAudience(Scopes.Read)));
        yield return new TestCaseData("assinatura inválida", (Func<string>)(() => TestTokens.BadSignature(Scopes.Read)));
        yield return new TestCaseData("malformado", (Func<string>)TestTokens.Malformed);
    }
}
