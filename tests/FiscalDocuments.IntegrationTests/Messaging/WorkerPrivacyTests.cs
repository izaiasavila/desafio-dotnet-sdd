using System.Text;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class WorkerPrivacyTests
{
    [Test]
    [Property("Requisito", "004/FR-014")]
    [Property("Requisito", "004/FR-017")]
    [Property("Requisito", "004/FR-025")]
    [Property("Requisito", "004/SC-008")]
    public async Task Nada_do_que_o_worker_publica_ou_registra_carrega_dado_pessoal()
    {
        await using var database = await TestDatabase.CreateAsync();
        var logs = new CapturingLoggerProvider();
        await using var worker = await WorkerTestHost.StartAsync(
            database.ConnectionString,
            configureServices: services => services.AddLogging(logging => logging.AddProvider(logs)));
        await using var probe = await BrokerProbe.ConnectAsync(TestEnvironment.RabbitMqUri, worker.Prefix);
        await probe.WaitForTopologyAsync();
        var cpf = SampleData.PersonCpf;
        var cnpj = SampleData.IssuerCnpj;
        var key = new NfeSample { Issuer = SampleData.IssuerCpf }.Key;
        var strange = new Dictionary<string, object?> { ["cpf"] = cpf, ["cnpj"] = cnpj, ["nome"] = "Cliente Exemplo" };

        await OutboxTestData.ExecuteAsync(database.ConnectionString, "ALTER TABLE daily_summaries ADD CONSTRAINT ck_privacidade CHECK (false) NOT VALID");
        await probe.PublishRawAsync(Encoding.UTF8.GetBytes(OutboxTestData.Payload(Guid.CreateVersion7())), cpf, "Cliente Exemplo", strange);
        await probe.PublishRawAsync(Encoding.UTF8.GetBytes(OutboxTestData.Payload(Guid.CreateVersion7()).TrimEnd('}') + $",\"cpf\":\"{cpf}\",\"chave\":\"{key}\"}}"), cpf, "Cliente Exemplo", strange);
        await probe.PublishRawAsync(Encoding.UTF8.GetBytes($"nome Cliente Exemplo {cpf} {cnpj} {key}"), cnpj, cpf, strange);

        await OutboxTestData.EventuallyAsync(async () => await probe.CountAsync(probe.ErrorQueue) == 1 && await probe.CountAsync(probe.RejectedQueue) == 2);
        await Task.Delay(500);

        var published = new List<ProbedMessage>();
        foreach (var queue in new[] { probe.ErrorQueue, probe.RejectedQueue, probe.WaitQueue(300), probe.WaitQueue(600), probe.WaitQueue(900) })
        {
            published.AddRange(await probe.PeekAsync(queue));
        }

        var forbidden = new[] { cpf, cnpj, key, "Cliente Exemplo", TestEnvironment.RabbitMqUri, Convert.ToBase64String(TestKeys.CipherKey) };
        foreach (var message in published)
        {
            var text = string.Join('|', message.BodyText, message.MessageId, message.Type, string.Join('|', message.Headers.Select(h => h.Key + "=" + (h.Value is byte[] b ? Encoding.UTF8.GetString(b) : h.Value))));
            foreach (var value in forbidden)
            {
                text.Should().NotContain(value);
            }
        }

        var logged = string.Join('\n', logs.Entries);
        foreach (var value in forbidden)
        {
            logged.Should().NotContain(value);
        }

        logs.Entries.Should().NotBeEmpty();
    }
}
