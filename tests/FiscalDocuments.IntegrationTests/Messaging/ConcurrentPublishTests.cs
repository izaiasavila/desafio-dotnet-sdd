using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class ConcurrentPublishTests
{
    [Test]
    [Property("Requisito", "004/FR-003")]
    [Property("Requisito", "004/SC-002")]
    public async Task Dois_workers_publicam_cada_evento_por_um_so_e_uma_vez()
    {
        await using var database = await TestDatabase.CreateAsync();
        var prefix = WorkerTestHost.NewPrefix();
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, prefix);
        await probe.DeclareProbeAsync();
        await using var first = await WorkerTestHost.StartAsync(database.ConnectionString, prefix);
        await using var second = await WorkerTestHost.StartAsync(database.ConnectionString, prefix);

        for (var repetition = 1; repetition <= 20; repetition++)
        {
            await probe.PurgeAsync(probe.ProbeQueue);
            var ids = new List<Guid>();
            for (var i = 0; i < 50; i++)
            {
                ids.Add(await OutboxTestData.InsertAsync(database.ConnectionString));
            }

            await OutboxTestData.EventuallyAsync(
                async () => await OutboxTestData.CountAsync(database.ConnectionString, "sent_at IS NULL") == 0,
                because: $"repetição {repetition}");
            await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.ProbeQueue) >= 50, because: $"repetição {repetition}");
            await Task.Delay(300);

            var messages = await probe.PeekAsync(probe.ProbeQueue);
            messages.Should().HaveCount(50, $"repetição {repetition}");
            messages.Select(m => m.MessageId).Should().OnlyHaveUniqueItems().And.BeEquivalentTo(ids.Select(id => id.ToString()));
        }
    }
}
