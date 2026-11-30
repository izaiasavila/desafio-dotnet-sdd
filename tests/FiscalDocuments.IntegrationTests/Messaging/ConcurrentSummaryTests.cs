using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class ConcurrentSummaryTests
{
    [Test]
    [Property("Requisito", "004/FR-009")]
    [Property("Requisito", "004/SC-003")]
    [Property("Requisito", "004/SC-004")]
    public async Task Eventos_simultaneos_do_mesmo_dia_somam_exato_e_repetidos_somam_uma_vez()
    {
        await using var database = await TestDatabase.CreateAsync();
        var prefix = WorkerTestHost.NewPrefix();
        await using var first = await WorkerTestHost.StartAsync(database.ConnectionString, prefix);
        await using var second = await WorkerTestHost.StartAsync(database.ConnectionString, prefix);
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, prefix);
        await probe.WaitForQueueAsync(probe.SummaryQueue);

        for (var repetition = 1; repetition <= 20; repetition++)
        {
            var day = new DateOnly(2026, 1, 1).AddDays(repetition);
            var date = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var repeated = Guid.CreateVersion7();
            var publishes = Enumerable.Range(0, 10)
                .Select(_ => Task.Run(() => probe.PublishEventAsync(Guid.CreateVersion7(), "Nfe", date, "PE", 10.01m)))
                .Concat(Enumerable.Range(0, 3).Select(_ => Task.Run(() => probe.PublishEventAsync(repeated, "Nfe", date, "PE", 10.01m))));

            await Task.WhenAll(publishes);

            await OutboxTestData.EventuallyAsync(
                async () => (await SummaryTestData.RowsAsync(database.ConnectionString)).Any(row => row.Day == day && row.DocumentCount == 11),
                because: $"repetição {repetition}");
            await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.SummaryQueue) == 0, because: $"repetição {repetition}");
            await Task.Delay(200);

            var row = (await SummaryTestData.RowsAsync(database.ConnectionString)).Single(r => r.Day == day);
            row.DocumentCount.Should().Be(11, $"repetição {repetition}");
            row.TotalAmount.Should().Be(110.11m, $"repetição {repetition}");
        }
    }
}
