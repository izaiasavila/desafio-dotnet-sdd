using System.Globalization;
using System.Text;
using FiscalDocuments.Application.Documents.GetDocumentXml;
using FiscalDocuments.Infrastructure.Xml;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.LoadSeed;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Load;

public sealed class LoadSeedTests
{
    private const int Quantity = 300;

    private static ServiceProvider Services(string connectionString) =>
        MassSeeder.BuildServices(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:FiscalDocuments"] = connectionString,
            [$"Encryption:Keys:{TestKeys.ActiveKeyId}"] = Convert.ToBase64String(TestKeys.CipherKey),
            ["Encryption:ActiveKeyId"] = TestKeys.ActiveKeyId,
            ["Encryption:IndexKey"] = Convert.ToBase64String(TestKeys.IndexKey),
        }).Build());

    private static async Task<long> CountAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public async Task Semeia_pelo_caso_de_uso_sem_deixar_evento_pendente_nem_resumo()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var services = Services(database.ConnectionString);

        var result = await MassSeeder.RunAsync(services, Quantity, MassGenerator.DefaultSeed, parallelism: 4);

        result.Sent.Should().Be(Quantity);
        (await CountAsync(database.ConnectionString, "SELECT count(*) FROM documents")).Should().Be(Quantity);
        (await CountAsync(database.ConnectionString, "SELECT count(*) FROM outbox_messages")).Should().Be(Quantity);
        (await CountAsync(database.ConnectionString, "SELECT count(*) FROM outbox_messages WHERE sent_at IS NULL")).Should().Be(0);
        (await CountAsync(database.ConnectionString, "SELECT count(*) FROM daily_summaries")).Should().Be(0);
        (await CountAsync(database.ConnectionString, "SELECT count(*) FROM summarized_documents")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    [Property("Requisito", "005/FR-007")]
    public async Task O_XML_semeado_baixa_decifrado_e_passa_pelo_leitor()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var services = Services(database.ConnectionString);
        await MassSeeder.RunAsync(services, 20, MassGenerator.DefaultSeed, parallelism: 2);

        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT id, issuer_uf FROM documents ORDER BY id LIMIT 1", connection);
        await using var reader = await command.ExecuteReaderAsync();
        (await reader.ReadAsync()).Should().BeTrue();
        var id = reader.GetGuid(0);
        var uf = reader.GetString(1);

        await using var scope = services.CreateAsyncScope();
        var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new GetDocumentXmlQuery(id, "teste"));

        result.IsFailure.Should().BeFalse();
        var read = new FiscalXmlReader().Read(result.Value!);
        read.Error.Should().BeNull();
        read.Document!.IssuerUf.Value.Should().Be(uf);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public async Task A_mesma_semente_em_banco_novo_gera_as_mesmas_chaves_de_acesso()
    {
        var first = await SeedKeysAsync();
        var second = await SeedKeysAsync();

        second.Should().Equal(first);
        first.Should().HaveCount(Quantity);
    }

    private static async Task<List<string>> SeedKeysAsync()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using var services = Services(database.ConnectionString);
        await MassSeeder.RunAsync(services, Quantity, MassGenerator.DefaultSeed, parallelism: 4);

        var keys = new List<string>();
        await using var connection = new NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT access_key FROM documents ORDER BY access_key", connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            keys.Add(reader.GetString(0));
        }

        return keys;
    }
}
