using FiscalDocuments.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FiscalDocuments.Infrastructure.Persistence.Configurations;

internal sealed class DocumentRowConfiguration : IEntityTypeConfiguration<DocumentRow>
{
    public void Configure(EntityTypeBuilder<DocumentRow> builder)
    {
        builder.ToTable("documents");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(row => row.Type).HasColumnName("type").IsRequired();
        builder.Property(row => row.AccessKeyHash).HasColumnName("access_key_hash").IsRequired();
        builder.Property(row => row.AccessKey).HasColumnName("access_key").IsRequired();
        builder.Property(row => row.Number).HasColumnName("number").IsRequired();
        builder.Property(row => row.Series).HasColumnName("series").IsRequired();
        builder.Property(row => row.IssuedAt).HasColumnName("issued_at");
        builder.Property(row => row.IssueDate).HasColumnName("issue_date");
        builder.Property(row => row.IssuerDocumentHash).HasColumnName("issuer_document_hash").IsRequired();
        builder.Property(row => row.IssuerDocument).HasColumnName("issuer_document").IsRequired();
        builder.Property(row => row.IssuerUf).HasColumnName("issuer_uf").HasColumnType("char(2)").IsRequired();
        builder.Property(row => row.RecipientDocumentHash).HasColumnName("recipient_document_hash");
        builder.Property(row => row.RecipientDocument).HasColumnName("recipient_document");
        builder.Property(row => row.TotalAmount).HasColumnName("total_amount").HasColumnType("numeric(17,2)");
        builder.Property(row => row.ContentSha256).HasColumnName("content_sha256").IsRequired();
        builder.Property(row => row.Status).HasColumnName("status").IsRequired();
        builder.Property(row => row.ReceivedAt).HasColumnName("received_at");
        builder.Property(row => row.UpdatedAt).HasColumnName("updated_at");
        builder.Property(row => row.DeletedAt).HasColumnName("deleted_at");
        builder.Property(row => row.Version).IsRowVersion();

        builder.HasIndex(row => new { row.Type, row.AccessKeyHash })
            .IsUnique()
            .HasDatabaseName("ux_documents_type_access_key_hash");

        builder.HasIndex(row => new { row.IssuedAt, row.Id })
            .IsDescending(true, true)
            .HasFilter("deleted_at IS NULL")
            .HasDatabaseName("ix_documents_list");
        builder.HasIndex(row => row.IssueDate).HasDatabaseName("ix_documents_issue_date");
        builder.HasIndex(row => row.IssuerDocumentHash).HasDatabaseName("ix_documents_issuer_hash");
        builder.HasIndex(row => row.RecipientDocumentHash).HasDatabaseName("ix_documents_recipient_hash");
        builder.HasIndex(row => row.AccessKeyHash).HasDatabaseName("ix_documents_access_key_hash");

        builder.HasOne(row => row.Content)
            .WithOne()
            .HasForeignKey<DocumentContentRow>(content => content.DocumentId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DocumentContentRowConfiguration : IEntityTypeConfiguration<DocumentContentRow>
{
    public void Configure(EntityTypeBuilder<DocumentContentRow> builder)
    {
        builder.ToTable("document_contents");
        builder.HasKey(row => row.DocumentId);
        builder.Property(row => row.DocumentId).HasColumnName("document_id").ValueGeneratedNever();
        builder.Property(row => row.KeyId).HasColumnName("key_id").IsRequired();
        builder.Property(row => row.Nonce).HasColumnName("nonce").IsRequired();
        builder.Property(row => row.Ciphertext).HasColumnName("ciphertext").IsRequired();
        builder.Property(row => row.Tag).HasColumnName("tag").IsRequired();
    }
}

internal sealed class OutboxMessageRowConfiguration : IEntityTypeConfiguration<OutboxMessageRow>
{
    public void Configure(EntityTypeBuilder<OutboxMessageRow> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(row => row.Id);
        builder.Property(row => row.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(row => row.Type).HasColumnName("type").IsRequired();
        builder.Property(row => row.Payload).HasColumnName("payload").HasColumnType("jsonb").IsRequired();
        builder.Property(row => row.CreatedAt).HasColumnName("created_at");
        builder.Property(row => row.SentAt).HasColumnName("sent_at");

        builder.HasIndex(row => new { row.CreatedAt, row.Id })
            .HasFilter("sent_at IS NULL")
            .HasDatabaseName("ix_outbox_pending");
        builder.HasIndex(row => row.SentAt)
            .HasFilter("sent_at IS NOT NULL")
            .HasDatabaseName("ix_outbox_sent_at");
    }
}
