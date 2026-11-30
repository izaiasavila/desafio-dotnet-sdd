using FiscalDocuments.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FiscalDocuments.Infrastructure.Persistence.Configurations;

internal sealed class DailySummaryRowConfiguration : IEntityTypeConfiguration<DailySummaryRow>
{
    public void Configure(EntityTypeBuilder<DailySummaryRow> builder)
    {
        builder.ToTable("daily_summaries");
        builder.HasKey(row => new { row.Day, row.Type, row.IssuerUf });
        builder.Property(row => row.Day).HasColumnName("day");
        builder.Property(row => row.Type).HasColumnName("type").IsRequired();
        builder.Property(row => row.IssuerUf).HasColumnName("issuer_uf").HasColumnType("char(2)").IsRequired();
        builder.Property(row => row.DocumentCount).HasColumnName("document_count");

        // 26 inteiros e 2 decimais: cabe exato no decimal do .NET, do banco ao JSON (FR-010).
        builder.Property(row => row.TotalAmount).HasColumnName("total_amount").HasColumnType("numeric(28,2)");
    }
}

internal sealed class SummarizedDocumentRowConfiguration : IEntityTypeConfiguration<SummarizedDocumentRow>
{
    public void Configure(EntityTypeBuilder<SummarizedDocumentRow> builder)
    {
        builder.ToTable("summarized_documents");
        builder.HasKey(row => row.DocumentId);
        builder.Property(row => row.DocumentId).HasColumnName("document_id").ValueGeneratedNever();
    }
}
