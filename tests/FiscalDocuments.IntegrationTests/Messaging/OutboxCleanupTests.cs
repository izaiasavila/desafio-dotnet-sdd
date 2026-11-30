using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class OutboxCleanupTests
{
    [Test]
    [Property("Requisito", "004/FR-004")]
    public async Task Apaga_os_enviados_alem_da_retencao_e_mantem_os_outros_mesmo_com_dois_workers()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using (var migrate = await WorkerTestHost.StartAsync(database.ConnectionString))
        {
        }

        var now = DateTimeOffset.UtcNow;
        var old = await OutboxTestData.InsertAsync(database.ConnectionString, createdAt: now.AddDays(-10), sentAt: now.AddDays(-8));
        var recent = await OutboxTestData.InsertAsync(database.ConnectionString, createdAt: now.AddDays(-2), sentAt: now.AddDays(-1));
        var pending = await OutboxTestData.InsertAsync(database.ConnectionString, createdAt: now.AddDays(-9));

        var prefix = WorkerTestHost.NewPrefix();
        var starts = await Task.WhenAll(
            WorkerTestHost.StartAsync(database.ConnectionString, prefix),
            WorkerTestHost.StartAsync(database.ConnectionString, prefix));

        try
        {
            await OutboxTestData.EventuallyAsync(async () => !await OutboxTestData.ExistsAsync(database.ConnectionString, old));

            (await OutboxTestData.ExistsAsync(database.ConnectionString, recent)).Should().BeTrue();
            (await OutboxTestData.ExistsAsync(database.ConnectionString, pending)).Should().BeTrue();
        }
        finally
        {
            foreach (var worker in starts)
            {
                await worker.DisposeAsync();
            }
        }
    }
}
