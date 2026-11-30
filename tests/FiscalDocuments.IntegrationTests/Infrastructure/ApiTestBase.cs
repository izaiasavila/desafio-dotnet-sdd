using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.IntegrationTests.Infrastructure;

/// <summary>Base dos testes que usam a API real, com um banco só da classe de teste.</summary>
public abstract class ApiTestBase
{
    protected TestDatabase Database { get; private set; } = null!;

    protected ApiFactory Factory { get; private set; } = null!;

    protected HttpClient Client { get; private set; } = null!;

    protected virtual string EnvironmentName => "Development";

    protected virtual IReadOnlyDictionary<string, string?>? Configuration => null;

    protected abstract void ConfigureServices(IServiceCollection services);

    [OneTimeSetUp]
    public async Task StartApiAsync()
    {
        Database = await TestDatabase.CreateAsync();
        Factory = new ApiFactory(Database.ConnectionString, EnvironmentName, Configuration, ConfigureServices);
        Client = Factory.CreateClient();
    }

    [OneTimeTearDown]
    public async Task StopApiAsync()
    {
        Client?.Dispose();
        Factory?.Dispose();

        if (Database is not null)
        {
            await Database.DisposeAsync();
        }
    }

    protected static HttpRequestMessage Get(string url, string? token = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return request;
    }
}
