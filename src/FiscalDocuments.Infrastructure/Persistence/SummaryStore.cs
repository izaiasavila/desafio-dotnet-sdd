using System.Globalization;
using FiscalDocuments.Application.Documents.Ports;
using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

/// <summary>
/// A soma idempotente e atômica (research.md R8). Numa transação, o documento entra na inbox com
/// <c>ON CONFLICT DO NOTHING</c>; só se entrou, o resumo soma com <c>ON CONFLICT DO UPDATE</c> aritmético, sem ler e
/// regravar. A unicidade é pelo documento, não pela mensagem.
/// </summary>
public sealed class SummaryStore(FiscalDocumentsDbContext context) : ISummaryStore
{
    public async Task<SummaryOutcome> AddAsync(DocumentReceivedEvent received, CancellationToken cancellationToken)
    {
        var day = DateOnly.ParseExact(received.IssueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var inserted = await context.Database.ExecuteSqlAsync(
            $"INSERT INTO summarized_documents (document_id) VALUES ({received.DocumentId}) ON CONFLICT DO NOTHING",
            cancellationToken);

        if (inserted == 0)
        {
            await transaction.CommitAsync(cancellationToken);

            return SummaryOutcome.AlreadySummed;
        }

        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO daily_summaries (day, type, issuer_uf, document_count, total_amount)
            VALUES ({day}, {received.Type}, {received.IssuerUf}, 1, {received.TotalAmount})
            ON CONFLICT (day, type, issuer_uf) DO UPDATE SET
                document_count = daily_summaries.document_count + 1,
                total_amount = daily_summaries.total_amount + EXCLUDED.total_amount
            """,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return SummaryOutcome.Added;
    }
}
