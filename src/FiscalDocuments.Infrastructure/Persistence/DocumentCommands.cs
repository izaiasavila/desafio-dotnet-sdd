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

    /// <summary>
    /// Um <c>UPDATE</c> só de <c>deleted_at</c>: não toca no status, então não desfaz o que uma alteração
    /// concorrente acabou de gravar. Com versão, ela vai no <c>WHERE</c>.
    /// </summary>
    public async Task<DeleteOutcome> DeleteAsync(Guid id, string? version, CancellationToken cancellationToken)
    {
        var state = await ReadStateAsync(id, cancellationToken);

        if (state is null)
        {
            return DeleteOutcome.NotFound;
        }

        if (state.Value.Deleted)
        {
            return DeleteOutcome.AlreadyDeleted;
        }

        uint? expected = null;

        if (version is not null)
        {
            if (!uint.TryParse(version, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed != state.Value.Version)
            {
                return DeleteOutcome.Stale;
            }

            expected = parsed;
        }

        var now = clock.GetUtcNow();
        var query = context.Documents.Where(document => document.Id == id && document.DeletedAt == null);

        if (expected is { } version32)
        {
            query = query.Where(document => document.Version == version32);
        }

        if (await query.ExecuteUpdateAsync(set => set.SetProperty(document => document.DeletedAt, now), cancellationToken) == 1)
        {
            return DeleteOutcome.Deleted;
        }

        // Ninguém foi atingido: alguém excluiu antes, ou a versão mudou entre a leitura e a gravação.
        var after = await ReadStateAsync(id, cancellationToken);

        return after switch
        {
            null => DeleteOutcome.NotFound,
            { Deleted: true } => DeleteOutcome.AlreadyDeleted,
            _ => DeleteOutcome.Stale,
        };
    }

    private async Task<(bool Deleted, uint Version)?> ReadStateAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await context.Documents.AsNoTracking()
            .Where(document => document.Id == id)
            .Select(document => new { document.DeletedAt, document.Version })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? null : (row.DeletedAt is not null, row.Version);
    }
}
