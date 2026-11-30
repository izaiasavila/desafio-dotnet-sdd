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
}
