using System.Globalization;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Messaging;

/// <summary>Grava e lê o outbox direto no banco, para os testes do Worker não dependerem da API.</summary>
public static class OutboxTestData
{
    public static string Payload(Guid documentId, string type = "Nfe", string issueDate = "2026-05-10", string uf = "PE", decimal amount = 100m) =>
        string.Create(CultureInfo.InvariantCulture, $"{{\"documentId\":\"{documentId}\",\"type\":\"{type}\",\"issueDate\":\"{issueDate}\",\"issuerUf\":\"{uf}\",\"totalAmount\":{amount:0.00}}}");

    public static async Task<Guid> InsertAsync(string connectionString, string? payload = null, DateTimeOffset? createdAt = null, DateTimeOffset? sentAt = null)
    {
        var id = Guid.CreateVersion7();
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            "INSERT INTO outbox_messages (id, type, payload, created_at, sent_at) VALUES (@id, 'DocumentReceived', @payload::jsonb, @created, @sent)",
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("payload", payload ?? Payload(Guid.CreateVersion7()));
        command.Parameters.AddWithValue("created", createdAt ?? DateTimeOffset.UtcNow);
        command.Parameters.AddWithValue("sent", (object?)sentAt ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();

        return id;
    }

    public static async Task<long> CountAsync(string connectionString, string where)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"SELECT count(*) FROM outbox_messages WHERE {where}", connection);

        return (long)(await command.ExecuteScalarAsync())!;
    }

    public static async Task<bool> ExistsAsync(string connectionString, Guid id)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT count(*) FROM outbox_messages WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);

        return (long)(await command.ExecuteScalarAsync())! == 1;
    }

    public static async Task<long> ScalarAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        return Convert.ToInt64(await command.ExecuteScalarAsync(), CultureInfo.InvariantCulture);
    }

    public static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Espera a condição ficar verdadeira, conferindo de tempos em tempos, até o limite.</summary>
    public static async Task EventuallyAsync(Func<Task<bool>> condition, TimeSpan? timeout = null, string? because = null)
    {
        var limit = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(20));

        while (DateTime.UtcNow < limit)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"A condição não ficou verdadeira a tempo. {because}");
    }
}
