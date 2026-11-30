using Npgsql;

namespace FiscalDocuments.IntegrationTests.Messaging;

/// <summary>Uma linha do resumo como está no banco.</summary>
public sealed record SummaryRow(DateOnly Day, string Type, string IssuerUf, long DocumentCount, decimal TotalAmount);

public static class SummaryTestData
{
    public static async Task<IReadOnlyList<SummaryRow>> RowsAsync(string connectionString)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT day, type, issuer_uf, document_count, total_amount FROM daily_summaries ORDER BY day, type, issuer_uf", connection);
        var rows = new List<SummaryRow>();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(new SummaryRow(reader.GetFieldValue<DateOnly>(0), reader.GetString(1), reader.GetString(2), reader.GetInt64(3), reader.GetDecimal(4)));
        }

        return rows;
    }

    public static async Task<long> SummarizedCountAsync(string connectionString, Guid? documentId = null)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            documentId is null ? "SELECT count(*) FROM summarized_documents" : "SELECT count(*) FROM summarized_documents WHERE document_id = @id",
            connection);
        if (documentId is not null)
        {
            command.Parameters.AddWithValue("id", documentId.Value);
        }

        return (long)(await command.ExecuteScalarAsync())!;
    }

    public static async Task<long> TotalCountAsync(string connectionString) =>
        (await RowsAsync(connectionString)).Sum(row => row.DocumentCount);
}
