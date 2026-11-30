using System.Diagnostics;
using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class WorkerStartupTests
{
    private TestDatabase _database = null!;

    [OneTimeSetUp]
    public async Task CreateDatabaseAsync() => _database = await TestDatabase.CreateAsync();

    [OneTimeTearDown]
    public async Task DropDatabaseAsync() => await _database.DisposeAsync();

    [TestCase("ConnectionStrings:RabbitMq", "http://usuario:segredo-de-teste@host/", "ConnectionStrings:RabbitMq")]
    [TestCase("ConnectionStrings:RabbitMq", "", "ConnectionStrings:RabbitMq")]
    [TestCase("ConnectionStrings:FiscalDocuments", "segredo-de-teste", "ConnectionStrings:FiscalDocuments")]
    [TestCase("Messaging:Prefix", "Segredo De Teste", "Messaging:Prefix")]
    [TestCase("Messaging:DeliveryLimit", "1", "Messaging:DeliveryLimit")]
    [TestCase("Worker:Health:Port", "0", "Worker:Health:Port")]
    [TestCase("Worker:Outbox:BatchSize", "0", "Worker:Outbox:BatchSize")]
    [TestCase("Worker:Outbox:PollIntervalMilliseconds", "1", "Worker:Outbox:PollIntervalMilliseconds")]
    [TestCase("Worker:Outbox:RetentionDays", "0", "Worker:Outbox:RetentionDays")]
    [TestCase("Worker:Consumer:Prefetch", "0", "Worker:Consumer:Prefetch")]
    [TestCase("Worker:Consumer:RetryDelaysMilliseconds", "900,300", "Worker:Consumer:RetryDelaysMilliseconds")]
    [Property("Requisito", "004/FR-023")]
    public async Task Configuracao_invalida_derruba_a_subida_em_ate_10_segundos_citando_a_chave_sem_o_valor(string key, string value, string expectedKey)
    {
        var overrides = new Dictionary<string, string?> { [key] = value };
        await using var app = WorkerTestHost.Build(_database.ConnectionString, overrides: overrides);
        var clock = Stopwatch.StartNew();

        var start = () => app.StartAsync();
        var failure = await start.Should().ThrowAsync<Exception>();

        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
        var text = failure.Which.ToString();
        text.Should().Contain($"Configuração inválida: {expectedKey}:");
        if (value.Length > 3)
        {
            text.Should().NotContain(value);
        }
    }
}
