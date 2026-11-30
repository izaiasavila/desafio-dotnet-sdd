using System.Globalization;
using System.Text;
using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class RejectedMessageTests
{
    private const string Cpf = "12345678909";

    private static readonly string[] Codes =
        ["json_invalido", "nao_e_objeto", "corpo_grande_demais", "campo_ausente", "campo_a_mais", "campo_repetido", "valor_invalido", "tipo_desconhecido"];

    private static string Valid() => OutboxTestData.Payload(Guid.CreateVersion7());

    private static IEnumerable<(string Body, string? MessageId, string? Type)> Catalog()
    {
        yield return ("isto não é json", Guid.NewGuid().ToString(), "DocumentReceived");
        yield return ("[1,2]", Guid.NewGuid().ToString(), "DocumentReceived");
        yield return (Valid().TrimEnd('}') + $",\"cpf\":\"{Cpf}\"}}", Cpf, "Fulano");
        yield return ("{\"documentId\":\"" + Guid.NewGuid() + "\"}", null, null);
        yield return (Valid().TrimEnd('}') + ",\"type\":\"Cte\"}", "id com espaço", "DocumentReceived");
        yield return (Valid().Replace("\"PE\"", "\"XX\"", StringComparison.Ordinal), Guid.NewGuid().ToString(), "DocumentReceived");
        yield return (Valid().Replace("\"Nfe\"", "\"Nfce\"", StringComparison.Ordinal), Guid.NewGuid().ToString(), "DocumentReceived");
        yield return (Valid() + new string(' ', 5000), Guid.NewGuid().ToString(), "DocumentReceived");
        yield return (Valid().Replace("100.00", "-1", StringComparison.Ordinal), Guid.NewGuid().ToString(), "DocumentReceived");
        yield return (Valid().Replace("2026-05-10", "2026-02-30", StringComparison.Ordinal), Guid.NewGuid().ToString(), "DocumentReceived");
        yield return (string.Empty, Cpf, Cpf);
    }

    [Test]
    [Property("Requisito", "004/FR-016")]
    [Property("Requisito", "004/FR-017")]
    [Property("Requisito", "004/SC-007")]
    public async Task Mensagens_fora_do_contrato_vao_sem_corpo_para_as_rejeitadas_com_codigo_fechado_e_identificador_e_tipo_seguros()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var worker = await WorkerTestHost.StartAsync(database.ConnectionString);
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, worker.Prefix);
        await probe.WaitForTopologyAsync();
        var catalog = Catalog().ToList();
        catalog.Should().HaveCountGreaterThanOrEqualTo(10);

        foreach (var (body, messageId, type) in catalog)
        {
            await probe.PublishRawAsync(Encoding.UTF8.GetBytes(body), messageId, type, new Dictionary<string, object?> { ["cpf"] = Cpf });
        }

        await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.RejectedQueue) == catalog.Count);
        await Task.Delay(500);

        foreach (var message in await probe.PeekAsync(probe.RejectedQueue))
        {
            message.Body.Should().BeEmpty();
            Guid.TryParse(message.MessageId, out _).Should().BeTrue();
            message.Type.Should().BeOneOf("DocumentReceived", "unknown");
            message.Headers.Keys.Should().BeEquivalentTo(["x-reject-reason", "x-rejected-at", "x-dotnet-pub-seq-no"]);
            Convert.ToInt64(message.Headers["x-dotnet-pub-seq-no"], CultureInfo.InvariantCulture).Should().BePositive();
            Codes.Should().Contain(Text(message.Headers["x-reject-reason"]));
            DateTimeOffset.TryParse(Text(message.Headers["x-rejected-at"]), CultureInfo.InvariantCulture, DateTimeStyles.None, out _).Should().BeTrue();
        }

        (await probe.CountAsync(probe.SummaryQueue)).Should().Be(0);
        (await probe.CountAsync(probe.ErrorQueue)).Should().Be(0);
        (await probe.CountAsync(probe.WaitQueue(300))).Should().Be(0);
        (await SummaryTestData.TotalCountAsync(database.ConnectionString)).Should().Be(0);
    }

    private static string Text(object? value) => value is byte[] bytes ? Encoding.UTF8.GetString(bytes) : value?.ToString() ?? string.Empty;
}
