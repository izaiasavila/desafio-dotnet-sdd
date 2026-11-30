using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;

namespace FiscalDocuments.Api.Authentication;

public static class AuthenticationExtensions
{
    /// <summary>
    /// JWT validado a partir da seção <c>Authentication:Schemes:Bearer</c> (a mesma que o
    /// <c>dotnet user-jwts</c> escreve), uma política por escopo, e política padrão que nega:
    /// sem política declarada, o endpoint exige ao menos autenticação.
    /// </summary>
    public static IServiceCollection AddFiscalAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters.ValidateIssuer = true;
                options.TokenValidationParameters.ValidateAudience = true;
                options.TokenValidationParameters.ValidateLifetime = true;
                options.TokenValidationParameters.ValidateIssuerSigningKey = true;
            });

        services.AddSingleton<IAuthorizationHandler, ScopeAuthorizationHandler>();

        var authorization = services.AddAuthorizationBuilder();
        var authenticated = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();

        authorization.SetDefaultPolicy(authenticated);
        authorization.SetFallbackPolicy(authenticated);

        foreach (var scope in Scopes.All)
        {
            authorization.AddPolicy(scope, policy => policy
                .RequireAuthenticatedUser()
                .AddRequirements(new ScopeRequirement(scope)));
        }

        return services;
    }
}
