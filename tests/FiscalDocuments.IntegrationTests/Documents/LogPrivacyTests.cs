using System.Net;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class LogPrivacyTests : DocumentsApiTestBase
{
    private readonly CapturingLoggerProvider _logs = new();

    protected override void ConfigureServices(IServiceCollection services) =>
        services.AddLogging(logging => logging.AddProvider(_logs));

    [Test]
    [Property("Requisito", "002/FR-028")]
    public async Task Nenhum_envio_deixa_dado_pessoal_nem_segredo_em_log_ou_em_corpo_de_erro()
    {
        await ClearAsync();
        var person = new NfeSample { Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf };
        var bodies = new List<string>();

        async Task Send(string xml, HttpStatusCode? expected = null)
        {
            var response = await UploadAsync(xml);
            bodies.Add(await response.Content.ReadAsStringAsync());

            if (expected is not null)
            {
                response.StatusCode.Should().Be(expected);
            }
        }

        await Send(person.Build(), HttpStatusCode.Created);
        await Send(person.Build(), HttpStatusCode.OK);
        await Send(person.Build().Replace("Empresa Exemplo", "Outra Empresa", StringComparison.Ordinal), HttpStatusCode.Conflict);
        await Send(person.Build().Replace("<vNF>1500.00</vNF>", "<vNF>x</vNF>", StringComparison.Ordinal), HttpStatusCode.UnprocessableEntity);
        await Send("<nfeProc><NFe>", HttpStatusCode.UnprocessableEntity);

        await ExecuteAsync("ALTER TABLE document_contents ADD CONSTRAINT ck_log_falha CHECK (false) NOT VALID");

        try
        {
            await Send(new NfeSample { Issuer = SampleData.IssuerCpf, Number = "77" }.Build(), HttpStatusCode.InternalServerError);
        }
        finally
        {
            await ExecuteAsync("ALTER TABLE document_contents DROP CONSTRAINT ck_log_falha");
        }

        var everything = string.Join('\n', _logs.Entries.Concat(bodies));
        var forbidden = new[]
        {
            SampleData.IssuerCpf, SampleData.PersonCpf, SampleData.IssuerCnpj, SampleData.RecipientCnpj,
            person.Key, "Empresa Exemplo", "Cliente Exemplo", "<infNFe",
            Convert.ToBase64String(TestKeys.CipherKey), Convert.ToBase64String(TestKeys.IndexKey),
        };

        _logs.Entries.Should().NotBeEmpty("a falha injetada gera pelo menos um log de erro");

        foreach (var value in forbidden)
        {
            everything.Should().NotContain(value);
        }

        // O nome da restrição do banco é dado operacional: pode estar no log do servidor, nunca na resposta.
        string.Join('\n', bodies).Should().NotContain("ck_log_falha");
    }

    private async Task ExecuteAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
