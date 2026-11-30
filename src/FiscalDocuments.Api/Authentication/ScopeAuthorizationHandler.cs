using Microsoft.AspNetCore.Authorization;

namespace FiscalDocuments.Api.Authentication;

/// <summary>
/// Confere se o escopo exigido está no token. Aceita os escopos como um texto separado por espaço
/// (o que um provedor OAuth emite) e como várias claims <c>scope</c> (o que o <c>dotnet user-jwts</c>
/// gera). A comparação é exata.
/// </summary>
public sealed class ScopeAuthorizationHandler : AuthorizationHandler<ScopeRequirement>
{
    private const string ScopeClaim = "scope";

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ScopeRequirement requirement)
    {
        var granted = context.User.FindAll(ScopeClaim)
            .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        if (granted.Contains(requirement.Scope, StringComparer.Ordinal))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
