using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace FiscalDocuments.Infrastructure.Health;

/// <summary>A saúde da Api e do Worker, com o mesmo código: só o estado, em texto simples, sem detalhe (ADR 20).</summary>
public static class HealthEndpoints
{
    public const string ReadyTag = "ready";

    public static IServiceCollection AddFiscalHealth<TDatabaseCheck>(this IServiceCollection services)
        where TDatabaseCheck : class, IHealthCheck
    {
        services.AddHealthChecks().AddCheck<TDatabaseCheck>("database", tags: [ReadyTag]);

        return services;
    }

    /// <summary>
    /// <c>/health/live</c> não testa dependência. <c>/health/ready</c> testa o banco.
    /// As duas são anônimas e respondem só o estado, em texto simples, sem detalhe.
    /// </summary>
    public static IEndpointRouteBuilder MapHealth(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = WriteStatusAsync,
        }).AllowAnonymous();

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(ReadyTag),
            ResponseWriter = WriteStatusAsync,
        }).AllowAnonymous();

        return app;
    }

    private static Task WriteStatusAsync(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "text/plain";
        return context.Response.WriteAsync(report.Status.ToString());
    }
}
