using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class MigrationsTogetherTests
{
    [Test]
    [Property("Requisito", "004/FR-024")]
    public async Task Api_e_worker_subindo_juntos_aplicam_cada_migration_uma_vez()
    {
        for (var repetition = 1; repetition <= 20; repetition++)
        {
            await using var database = await TestDatabase.CreateAsync();
            using var api = new ApiFactory(database.ConnectionString);
            WorkerTestHost? worker = null;

            try
            {
                var apiStart = Task.Run(() => api.CreateClient().Dispose());
                var workerStart = Task.Run(async () => worker = await WorkerTestHost.StartAsync(database.ConnectionString));
                await Task.WhenAll(apiStart, workerStart);
            }
            finally
            {
                if (worker is not null)
                {
                    await worker.DisposeAsync();
                }
            }

            var applied = await OutboxTestData.ScalarAsync(database.ConnectionString, "SELECT count(*) FROM \"__EFMigrationsHistory\"");
            applied.Should().Be(4, $"repetição {repetition}");
        }
    }
}
