using FiscalDocuments.IntegrationTests.Infrastructure;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class IngestionMigrationTests
{
    private static async Task<List<string>> ColumnAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        var values = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            values.Add(reader.GetString(0));
        }

        return values;
    }

    [Test]
    [Property("Requisito", "002/FR-029")]
    public async Task Banco_vazio_ganha_as_tres_tabelas_e_o_indice_unico_e_a_segunda_subida_nao_altera_nada()
    {
        await using var database = await TestDatabase.CreateAsync();
        using (var first = new ApiFactory(database.ConnectionString))
        {
            first.CreateClient().Dispose();
        }

        var tables = await ColumnAsync(database.ConnectionString, "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' ORDER BY 1");
        var index = await ColumnAsync(database.ConnectionString, "SELECT indexdef FROM pg_indexes WHERE tablename = 'documents' AND indexname = 'ux_documents_type_access_key_hash'");
        var history = await ColumnAsync(database.ConnectionString, "SELECT \"MigrationId\" FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\" LIKE '%_Ingestao'");

        tables.Should().Contain(["documents", "document_contents", "outbox_messages"]);
        index.Should().ContainSingle().Which.Should().Contain("UNIQUE").And.Contain("(type, access_key_hash)");
        history.Should().ContainSingle();

        using (var second = new ApiFactory(database.ConnectionString))
        {
            second.CreateClient().Dispose();
        }

        (await ColumnAsync(database.ConnectionString, "SELECT \"MigrationId\" FROM \"__EFMigrationsHistory\"")).Should().HaveCount(4);
        (await ColumnAsync(database.ConnectionString, "SELECT table_name FROM information_schema.tables WHERE table_schema = 'public' ORDER BY 1")).Should().Equal(tables);
    }
}
