using Microsoft.AspNetCore.Authorization;

namespace FiscalDocuments.Api.Authentication;

public sealed class ScopeRequirement(string scope) : IAuthorizationRequirement
{
    public string Scope { get; } = scope;
}
