using FiscalDocuments.Application.Documents.Ports;
using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

/// <summary>A leitura do resumo de um dia, sem rastreamento, na ordem por tipo e UF.</summary>
public sealed class DaySummaryQueries(FiscalDocumentsDbContext context) : IDaySummaryQueries
{
    public async Task<IReadOnlyList<SummaryLine>> ForDayAsync(DateOnly day, string? issuerUf, CancellationToken cancellationToken)
    {
        var query = context.DailySummaries.AsNoTracking().Where(row => row.Day == day);

        if (issuerUf is not null)
        {
            query = query.Where(row => row.IssuerUf == issuerUf);
        }

        return await query
            .OrderBy(row => row.Type)
            .ThenBy(row => row.IssuerUf)
            .Select(row => new SummaryLine(row.Type, row.IssuerUf, row.DocumentCount, row.TotalAmount))
            .ToListAsync(cancellationToken);
    }
}
