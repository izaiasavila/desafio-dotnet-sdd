using System.Globalization;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

/// <summary>Alteração e exclusão. A versão é o <c>xmin</c>: o EF a põe no <c>WHERE</c> do <c>UPDATE</c>.</summary>
public sealed class DocumentCommands(FiscalDocumentsDbContext context, TimeProvider clock) : IDocumentCommands
{
    public async Task<(ReviewOutcome Outcome, DocumentDetail? Detail)> ReviewAsync(Guid id, string version, CancellationToken cancellationToken)
    {
        var row = await context.Documents.FirstOrDefaultAsync(document => document.Id == id, cancellationToken);

        if (row is null || row.DeletedAt is not null || !uint.TryParse(version, NumberStyles.None, CultureInfo.InvariantCulture, out var expected))
        {
            return (ReviewOutcome.Stale, null);
        }

        // A versão lida no detalhe é a que vai no WHERE: se a linha mudou depois, nenhuma linha é atingida.
        context.Entry(row).Property(document => document.Version).OriginalValue = expected;
        row.Status = DocumentStatus.Reviewed.ToString();
        row.UpdatedAt = clock.GetUtcNow();

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            context.ChangeTracker.Clear();

            return (ReviewOutcome.Stale, null);
        }

        return (ReviewOutcome.Applied, DocumentQueries.ToDetail(row));
    }

    public Task<DeleteOutcome> DeleteAsync(Guid id, string? version, CancellationToken cancellationToken) =>
        throw new NotImplementedException("A exclusão chega na User Story 5.");
}
