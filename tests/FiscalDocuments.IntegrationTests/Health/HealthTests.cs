using System.Diagnostics;
using System.Net;
using FiscalDocuments.Infrastructure.Health;
using FiscalDocuments.Infrastructure.Persistence;
using FiscalDocuments.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Health;

public sealed class HealthTests : ApiTestBase
{
    protected override void ConfigureServices(IServiceCollection services)
    {
    }

    [Test]
    [Property("Requisito", "001/FR-009")]
    public async Task Vida_e_prontidao_respondem_200_sem_token_e_sem_detalhe()
    {
        var live = await Client.SendAsync(Get("/health/live"));
        var ready = await Client.SendAsync(Get("/health/ready"));

        live.StatusCode.Should().Be(HttpStatusCode.OK);
        ready.StatusCode.Should().Be(HttpStatusCode.OK);
        (await live.Content.ReadAsStringAsync()).Should().Be("Healthy");
        (await ready.Content.ReadAsStringAsync()).Should().Be("Healthy");
        ready.Content.Headers.ContentType!.MediaType.Should().Be("text/plain");
    }

    [Test]
    [Property("Requisito", "001/FR-009")]
    [Property("Requisito", "001/FR-010")]
    [Property("Requisito", "001/SC-004")]
    public async Task Com_o_banco_removido_a_prontidao_vira_503_em_ate_5_segundos_e_a_vida_continua_200()
    {
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        (await client.SendAsync(Get("/health/ready"))).StatusCode.Should().Be(HttpStatusCode.OK);

        await DropDatabaseAsync(database.Name);

        var clock = Stopwatch.StartNew();
        var ready = await client.SendAsync(Get("/health/ready"));
        clock.Stop();
        var live = await client.SendAsync(Get("/health/live"));

        ready.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await ready.Content.ReadAsStringAsync()).Should().Be("Unhealthy");
        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
        live.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    [Property("Requisito", "001/FR-010")]
    [Property("Requisito", "001/SC-004")]
    public async Task Banco_inalcancavel_nao_prende_a_verificacao_alem_do_limite()
    {
        // Endereço sem rota: a conexão não completa, e só o limite da verificação a interrompe.
        var options = new DbContextOptionsBuilder<FiscalDocumentsDbContext>()
            .UseNpgsql(new NpgsqlConnectionStringBuilder
            {
                Host = "10.255.255.1",
                Database = "x",
                Username = "u",
                Password = "p",
                Timeout = 60,
            }.ConnectionString)
            .Options;
        await using var context = new FiscalDocumentsDbContext(options);
        var check = new DatabaseHealthCheck(context);

        var clock = Stopwatch.StartNew();
        var result = await check.CheckHealthAsync(new HealthCheckContext());
        clock.Stop();

        result.Status.Should().Be(HealthStatus.Unhealthy);
        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
    }

    private static async Task DropDatabaseAsync(string name)
    {
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(TestEnvironment.PostgresAdminConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)";
        await command.ExecuteNonQueryAsync();
    }
}
