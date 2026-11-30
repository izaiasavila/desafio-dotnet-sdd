using FiscalDocuments.Api.Authentication;
using FiscalDocuments.Api.Endpoints;
using FiscalDocuments.Api.Errors;
using FiscalDocuments.Application.Results;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.Probes;

/// <summary>Endpoints de prova em /api. Existem só nos testes, nunca na API.</summary>
public sealed class ProbeEndpoints : IEndpointGroup
{
    public const string CrashMessage = "segredo-interno-da-falha";

    private static IResult Crash() => throw new InvalidOperationException(CrashMessage);

    public void Map(RouteGroupBuilder api)
    {
        var probe = api.MapGroup("/probe");

        probe.MapGet("/read", () => Results.Ok(new { ok = true })).RequireScope(Scopes.Read);

        probe.MapGet("/write", () => Results.Ok(new { ok = true })).RequireScope(Scopes.Write);

        probe.MapGet("/error/{type}", async (ErrorType type, ISender sender) =>
                (await sender.Send(new ProbeErrorCommand(type))).ToHttpResult())
            .RequireScope(Scopes.Read);

        probe.MapGet("/crash", Crash).RequireScope(Scopes.Read);
    }
}

/// <summary>
/// Endpoint de prova sem escopo declarado, de propósito. Prova que a política padrão exige
/// autenticação e que a verificação de escopo em /api o aponta.
/// </summary>
public sealed class UnscopedProbeEndpoints : IEndpointGroup
{
    public void Map(RouteGroupBuilder api) =>
        api.MapGet("/probe/unscoped", () => Results.Ok(new { ok = true }));
}

public static class ProbeSetup
{
    /// <summary>Registra os handlers e os endpoints de prova. Com <paramref name="withUnscoped"/>, também o sem escopo.</summary>
    public static void Register(IServiceCollection services, bool withUnscoped = false)
    {
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssemblyContaining<ProbeErrorCommand>());
        services.AddEndpointGroup<ProbeEndpoints>();

        if (withUnscoped)
        {
            services.AddEndpointGroup<UnscopedProbeEndpoints>();
        }
    }

    public static void RegisterWithUnscoped(IServiceCollection services) => Register(services, withUnscoped: true);
}
