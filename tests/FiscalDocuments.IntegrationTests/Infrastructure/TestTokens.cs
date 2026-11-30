using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FiscalDocuments.IntegrationTests.Infrastructure;

/// <summary>
/// Gera tokens de teste. A chave de assinatura é criada a cada execução da suíte e nunca
/// vem de configuração, do repositório ou do <c>user-secrets</c>.
/// </summary>
public static class TestTokens
{
    public const string Issuer = "https://tokens.fiscal-tests.local";
    public const string Audience = "fiscal-documents-tests";

    private static readonly JsonWebTokenHandler Handler = new();

    public static SymmetricSecurityKey SigningKey { get; } = NewKey();

    private static SymmetricSecurityKey OtherKey { get; } = NewKey();

    /// <summary>Token válido com cada escopo em uma claim <c>scope</c> própria.</summary>
    public static string WithScopes(params string[] scopes) =>
        Create(scopes.Select(scope => new Claim("scope", scope)));

    /// <summary>Token válido com todos os escopos numa só claim <c>scope</c>, separados por espaço.</summary>
    public static string WithSpaceSeparatedScopes(params string[] scopes) =>
        Create([new Claim("scope", string.Join(' ', scopes))]);

    /// <summary>Token válido sem nenhum escopo.</summary>
    public static string WithoutScopes() => Create([]);

    public static string Expired(params string[] scopes) =>
        Create(scopes.Select(scope => new Claim("scope", scope)), expires: DateTime.UtcNow.AddMinutes(-10));

    public static string WrongIssuer(params string[] scopes) =>
        Create(scopes.Select(scope => new Claim("scope", scope)), issuer: "https://outro-emissor.local");

    public static string WrongAudience(params string[] scopes) =>
        Create(scopes.Select(scope => new Claim("scope", scope)), audience: "outra-audiencia");

    public static string BadSignature(params string[] scopes) =>
        Create(scopes.Select(scope => new Claim("scope", scope)), key: OtherKey);

    /// <summary>Token válido de um cliente com o <c>sub</c> dado.</summary>
    public static string ForClient(string subject, params string[] scopes) =>
        Create(scopes.Select(scope => new Claim("scope", scope)), subject: subject);

    /// <summary>Token válido sem a claim <c>sub</c>.</summary>
    public static string WithoutSubject(params string[] scopes) =>
        Create(scopes.Select(scope => new Claim("scope", scope)), subject: null);

    public static string Malformed() => "isto.nao.e-um-token";

    private static string Create(
        IEnumerable<Claim> claims,
        string issuer = Issuer,
        string audience = Audience,
        DateTime? expires = null,
        SecurityKey? key = null,
        string? subject = "cliente-de-teste")
    {
        var now = DateTime.UtcNow;
        var expiration = expires ?? now.AddMinutes(30);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = expiration < now ? expiration.AddMinutes(-30) : now.AddMinutes(-1),
            IssuedAt = expiration < now ? expiration.AddMinutes(-30) : now.AddMinutes(-1),
            Expires = expiration,
            Subject = new ClaimsIdentity(subject is null ? claims : [new Claim("sub", subject), .. claims]),
            SigningCredentials = new SigningCredentials(key ?? SigningKey, SecurityAlgorithms.HmacSha256),
        };

        return Handler.CreateToken(descriptor);
    }

    private static SymmetricSecurityKey NewKey() => new(RandomNumberGenerator.GetBytes(32));
}
