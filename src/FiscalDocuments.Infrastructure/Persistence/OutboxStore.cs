using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace FiscalDocuments.Infrastructure.Persistence;

/// <summary>
/// O outbox visto pelo Worker. O lote é travado com <c>FOR UPDATE SKIP LOCKED</c> numa transação: dois Workers
/// nunca pegam a mesma linha, e um Worker que cai devolve o lote inteiro aos pendentes (research.md R2).
/// </summary>
public sealed class OutboxStore(FiscalDocumentsDbContext context, TimeProvider clock) : IOutboxStore
{
    public async Task<IOutboxBatch> ClaimPendingAsync(int batchSize, CancellationToken cancellationToken)
    {
        var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var rows = await context.OutboxMessages
                .FromSqlRaw(
                    "SELECT * FROM outbox_messages WHERE sent_at IS NULL ORDER BY created_at, id LIMIT {0} FOR UPDATE SKIP LOCKED",
                    batchSize)
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            return new OutboxBatch(context, transaction, clock, [.. rows.Select(ToPending)]);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }
    }

    public Task<int> DeleteSentBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) =>
        context.OutboxMessages
            .Where(row => row.SentAt != null && row.SentAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);

    private static PendingEvent ToPending(OutboxMessageRow row) => new(row.Id, row.Type, row.Payload, row.CreatedAt);

    private sealed class OutboxBatch(
        FiscalDocumentsDbContext context,
        IDbContextTransaction transaction,
        TimeProvider clock,
        IReadOnlyList<PendingEvent> events) : IOutboxBatch
    {
        public IReadOnlyList<PendingEvent> Events { get; } = events;

        public Task MarkSentAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
        {
            var now = clock.GetUtcNow();
            var list = ids.ToList();

            return context.OutboxMessages
                .Where(row => list.Contains(row.Id))
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.SentAt, now), cancellationToken);
        }

        public Task CommitAsync(CancellationToken cancellationToken) => transaction.CommitAsync(cancellationToken);

        public ValueTask DisposeAsync() => transaction.DisposeAsync();
    }
}
