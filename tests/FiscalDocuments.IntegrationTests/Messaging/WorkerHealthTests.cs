using System.Diagnostics;
using System.Net;
using FiscalDocuments.IntegrationTests.Infrastructure;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class WorkerHealthTests
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    private static async Task<(HttpStatusCode Status, string Body, TimeSpan Elapsed)> GetAsync(string url)
    {
        var clock = Stopwatch.StartNew();
        using var response = await Http.GetAsync(url);

        return (response.StatusCode, await response.Content.ReadAsStringAsync(), clock.Elapsed);
    }

    [Test]
    [Property("Requisito", "004/FR-022")]
    public async Task Com_tudo_no_ar_vivo_e_pronto_respondem_200_so_com_o_estado()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var worker = await WorkerTestHost.StartAsync(database.ConnectionString);

        await OutboxTestData.EventuallyAsync(async () => (await GetAsync(worker.HealthUrl + "/health/ready")).Status == HttpStatusCode.OK);
        var live = await GetAsync(worker.HealthUrl + "/health/live");
        var ready = await GetAsync(worker.HealthUrl + "/health/ready");

        live.Should().Be((HttpStatusCode.OK, "Healthy", live.Elapsed));
        ready.Should().Be((HttpStatusCode.OK, "Healthy", ready.Elapsed));
    }

    [Test]
    [Property("Requisito", "004/FR-022")]
    [Property("Requisito", "004/SC-009")]
    public async Task Sem_o_broker_vivo_responde_200_e_pronto_503_em_ate_5_segundos()
    {
        await using var database = await TestDatabase.CreateAsync();
        var (_, unreachable) = DedicatedBroker.ReserveAddress();
        await using var worker = await WorkerTestHost.StartAsync(database.ConnectionString, rabbitMqUri: unreachable);

        var live = await GetAsync(worker.HealthUrl + "/health/live");
        var ready = await GetAsync(worker.HealthUrl + "/health/ready");

        live.Status.Should().Be(HttpStatusCode.OK);
        ready.Status.Should().Be(HttpStatusCode.ServiceUnavailable);
        ready.Body.Should().Be("Unhealthy");
        ready.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
    }

    [Test]
    [Property("Requisito", "004/FR-022")]
    [Property("Requisito", "004/SC-009")]
    public async Task Sem_o_banco_vivo_responde_200_e_pronto_503_em_ate_5_segundos()
    {
        var database = await TestDatabase.CreateAsync();
        await using var worker = await WorkerTestHost.StartAsync(database.ConnectionString);
        await OutboxTestData.EventuallyAsync(async () => (await GetAsync(worker.HealthUrl + "/health/ready")).Status == HttpStatusCode.OK);

        await using (var admin = new NpgsqlConnection(TestEnvironment.PostgresAdminConnectionString))
        {
            await admin.OpenAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{database.Name}\" WITH (FORCE)", admin);
            await drop.ExecuteNonQueryAsync();
        }

        var live = await GetAsync(worker.HealthUrl + "/health/live");
        var ready = await GetAsync(worker.HealthUrl + "/health/ready");

        live.Status.Should().Be(HttpStatusCode.OK);
        ready.Status.Should().Be(HttpStatusCode.ServiceUnavailable);
        ready.Body.Should().Be("Unhealthy");
        ready.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
    }
}
