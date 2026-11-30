using Npgsql;

namespace FiscalDocuments.IntegrationTests.Infrastructure;

/// <summary>
/// Um banco só do teste, criado no servidor dos testes e removido no fim.
/// O nome sempre começa com <see cref="NamePrefix"/>, e nunca é o banco de desenvolvimento.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    public const string NamePrefix = "fiscal_tests_";

    private TestDatabase(string name, string connectionString)
    {
        Name = name;
        ConnectionString = connectionString;
    }

    public string Name { get; }

    public string ConnectionString { get; }

    public static async Task<TestDatabase> CreateAsync()
    {
        var name = NamePrefix + Guid.NewGuid().ToString("N");

        await using (var connection = new NpgsqlConnection(TestEnvironment.PostgresAdminConnectionString))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = $"CREATE DATABASE \"{name}\"";
            await command.ExecuteNonQueryAsync();
        }

        var connectionString = new NpgsqlConnectionStringBuilder(TestEnvironment.PostgresAdminConnectionString)
        {
            Database = name,
        }.ConnectionString;

        return new TestDatabase(name, connectionString);
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();

        await using var connection = new NpgsqlConnection(TestEnvironment.PostgresAdminConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP DATABASE IF EXISTS \"{Name}\" WITH (FORCE)";
        await command.ExecuteNonQueryAsync();
    }
}
