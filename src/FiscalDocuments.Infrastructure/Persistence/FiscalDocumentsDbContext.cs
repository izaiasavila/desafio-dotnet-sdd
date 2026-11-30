using FiscalDocuments.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class FiscalDocumentsDbContext(DbContextOptions<FiscalDocumentsDbContext> options)
    : DbContext(options)
{
    public DbSet<DocumentRow> Documents => Set<DocumentRow>();

    public DbSet<DocumentContentRow> DocumentContents => Set<DocumentContentRow>();

    public DbSet<OutboxMessageRow> OutboxMessages => Set<OutboxMessageRow>();

    public DbSet<DailySummaryRow> DailySummaries => Set<DailySummaryRow>();

    public DbSet<SummarizedDocumentRow> SummarizedDocuments => Set<SummarizedDocumentRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FiscalDocumentsDbContext).Assembly);
    }
}
