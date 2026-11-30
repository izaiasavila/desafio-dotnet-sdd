using FiscalDocuments.Api.Authentication;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.IntegrationTests.Probes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.Authorization;

public sealed class EndpointScopeTests
{
    /// <summary>Endpoints de /api que não exigem um dos quatro escopos, ou que permitem acesso anônimo.</summary>
    private static List<string> FindEndpointsWithoutScope(IServiceProvider services)
    {
        var endpoints = services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
            .ToList();

        endpoints.Should().NotBeEmpty("a verificação não pode passar sem ter visto nenhum endpoint de /api");

        return endpoints
            .Where(endpoint =>
            {
                var allowsAnonymous = endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null;
                var declaresScope = endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>()
                    .Any(data => data.Policy is not null && Scopes.All.Contains(data.Policy));

                return allowsAnonymous || !declaresScope;
            })
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .ToList();
    }

    [Test]
    [Property("Requisito", "001/FR-004")]
    [Property("Requisito", "001/FR-005")]
    [Property("Requisito", "001/SC-002")]
    public async Task Todo_endpoint_de_api_declara_um_dos_quatro_escopos()
    {
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(database.ConnectionString, configureServices: services => ProbeSetup.Register(services));
        using var client = factory.CreateClient();

        FindEndpointsWithoutScope(factory.Services).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-005")]
    [Property("Requisito", "001/SC-002")]
    public async Task Endpoint_de_api_sem_escopo_e_apontado_pela_verificacao()
    {
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(
            database.ConnectionString,
            configureServices: ProbeSetup.RegisterWithUnscoped);
        using var client = factory.CreateClient();

        FindEndpointsWithoutScope(factory.Services).Should().Equal("/api/probe/unscoped");
    }
}
