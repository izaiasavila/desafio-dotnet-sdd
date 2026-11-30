using FiscalDocuments.Api.Authentication;

namespace FiscalDocuments.Api.Endpoints;

public static class EndpointExtensions
{
    public const string ApiPrefix = "/api";

    public static IServiceCollection AddEndpointGroup<TGroup>(this IServiceCollection services)
        where TGroup : class, IEndpointGroup
    {
        services.AddSingleton<IEndpointGroup, TGroup>();
        return services;
    }

    public static RouteGroupBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup(ApiPrefix);

        foreach (var group in app.ServiceProvider.GetServices<IEndpointGroup>())
        {
            group.Map(api);
        }

        return api;
    }

    /// <summary>Declara o escopo que o endpoint exige. Todo endpoint de /api deve chamar isto.</summary>
    public static TBuilder RequireScope<TBuilder>(this TBuilder builder, string scope)
        where TBuilder : IEndpointConventionBuilder
    {
        if (!Scopes.All.Contains(scope))
        {
            throw new ArgumentException($"Escopo desconhecido: {scope}.", nameof(scope));
        }

        return builder.RequireAuthorization(scope);
    }
}
