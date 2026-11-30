using FiscalDocuments.IntegrationTests.Infrastructure;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Persistence;

public sealed class MigrationTests
{
    private static readonly string[] ExpectedMigrations = ["Fundacao", "Ingestao", "Gerenciamento", "ProcessamentoAssincrono"];

    private static void AssertExpected(List<string> applied, string because = "")
    {
        applied.Should().HaveCount(ExpectedMigrations.Length, because);
        applied.Zip(ExpectedMigrations).Should().OnlyContain(pair => pair.First.EndsWith("_" + pair.Second, StringComparison.Ordinal), because);
    }

    private static async Task<List<string>> AppliedMigrationsAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT \"MigrationId\" FROM \"__EFMigrationsHistory\" ORDER BY \"MigrationId\"";
        var ids = new List<string>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            ids.Add(reader.GetString(0));
        }

        return ids;
    }

    [Test]
    [Property("Requisito", "001/FR-014")]
    public async Task Banco_vazio_fica_na_versao_mais_recente_do_esquema()
    {
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(database.ConnectionString);

        using var client = factory.CreateClient();

        var applied = await AppliedMigrationsAsync(database.ConnectionString);
        AssertExpected(applied);
    }

    [Test]
    [Property("Requisito", "001/FR-014")]
    [Property("Requisito", "001/SC-006")]
    public async Task Duas_instancias_subindo_juntas_aplicam_cada_migration_uma_vez_sem_falhar()
    {
        for (var repetition = 1; repetition <= 20; repetition++)
        {
            await using var database = await TestDatabase.CreateAsync();
            using var first = new ApiFactory(database.ConnectionString);
            using var second = new ApiFactory(database.ConnectionString);

            var starts = await Task.WhenAll(
                Task.Run(() => Capture(() => first.CreateClient().Dispose())),
                Task.Run(() => Capture(() => second.CreateClient().Dispose())));

            starts.Should().OnlyContain(failure => failure == null, $"repetição {repetition}");
            var applied = await AppliedMigrationsAsync(database.ConnectionString);
            AssertExpected(applied, $"repetição {repetition}");
        }
    }

    [Test]
    [Property("Requisito", "001/FR-014")]
    public async Task Falha_ao_aplicar_o_esquema_impede_a_subida_diz_o_motivo_e_nao_deixa_a_migration_registrada()
    {
        await using var database = await TestDatabase.CreateAsync();
        await using (var connection = new NpgsqlConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();

            // Tabela de histórico incompatível: a aplicação da migration não consegue registrar a versão.
            command.CommandText = "CREATE TABLE \"__EFMigrationsHistory\" (coluna_errada text)";
            await command.ExecuteNonQueryAsync();
        }

        using var factory = new ApiFactory(database.ConnectionString);

        var start = () => factory.CreateClient();
        var failure = start.Should().Throw<Exception>().Which;

        failure.ToString().Should().Contain("MigrationId");
        await using var check = new NpgsqlConnection(database.ConnectionString);
        await check.OpenAsync();
        await using var count = check.CreateCommand();
        count.CommandText = "SELECT count(*) FROM information_schema.columns WHERE table_name = '__EFMigrationsHistory' AND column_name = 'MigrationId'";
        ((long)(await count.ExecuteScalarAsync())!).Should().Be(0, "nenhum esquema pela metade");
    }

    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
