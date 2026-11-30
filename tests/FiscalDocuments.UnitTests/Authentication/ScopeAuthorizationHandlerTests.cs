using System.Security.Claims;
using FiscalDocuments.Api.Authentication;
using Microsoft.AspNetCore.Authorization;

namespace FiscalDocuments.UnitTests.Authentication;

public sealed class ScopeAuthorizationHandlerTests
{
    private static async Task<bool> SucceedsAsync(string requiredScope, params Claim[] claims)
    {
        var requirement = new ScopeRequirement(requiredScope);
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "teste"));
        var context = new AuthorizationHandlerContext([requirement], user, resource: null);

        await new ScopeAuthorizationHandler().HandleAsync(context);

        return context.HasSucceeded;
    }

    [Test]
    [Property("Requisito", "001/FR-003")]
    public async Task Aceita_escopos_num_texto_separado_por_espaco()
    {
        var result = await SucceedsAsync(Scopes.Write, new Claim("scope", "documents:read documents:write"));

        result.Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "001/FR-003")]
    public async Task Aceita_escopos_em_varias_claims()
    {
        var result = await SucceedsAsync(
            Scopes.Xml,
            new Claim("scope", "documents:read"),
            new Claim("scope", "documents:xml"));

        result.Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "001/FR-002")]
    public async Task Recusa_quando_o_escopo_exigido_nao_esta_no_token()
    {
        var result = await SucceedsAsync(Scopes.Delete, new Claim("scope", "documents:read documents:write"));

        result.Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "001/FR-002")]
    public async Task Recusa_token_sem_nenhuma_claim_de_escopo()
    {
        var result = await SucceedsAsync(Scopes.Read, new Claim("sub", "alguem"));

        result.Should().BeFalse();
    }

    [TestCase("documents:readx")]
    [TestCase("xdocuments:read")]
    [TestCase("documents:")]
    [TestCase("DOCUMENTS:READ")]
    [Property("Requisito", "001/FR-002")]
    public async Task Recusa_escopo_parecido_porque_a_comparacao_e_exata(string scopeInToken)
    {
        var result = await SucceedsAsync(Scopes.Read, new Claim("scope", scopeInToken));

        result.Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "001/FR-003")]
    public async Task Ignora_espacos_repetidos_entre_escopos()
    {
        var result = await SucceedsAsync(Scopes.Read, new Claim("scope", "  documents:write    documents:read "));

        result.Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "001/FR-002")]
    public void Os_quatro_escopos_do_sistema_sao_os_do_adr_13()
    {
        Scopes.All.Should().BeEquivalentTo(
            ["documents:read", "documents:write", "documents:delete", "documents:xml"]);
    }
}
