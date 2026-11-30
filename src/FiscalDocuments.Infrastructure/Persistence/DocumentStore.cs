using System.Text.Json;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FiscalDocuments.Infrastructure.Persistence;

/// <summary>Grava documento, conteúdo cifrado e evento num só <c>SaveChanges</c>, ou seja, numa transação.</summary>
public sealed class DocumentStore(FiscalDocumentsDbContext context) : IDocumentStore
{
    private const string UniqueViolation = "23505";

    public async Task<ExistingDocument?> FindAsync(DocumentType type, byte[] accessKeyHash, CancellationToken cancellationToken)
    {
        var typeName = type.ToString();

        var row = await context.Documents.AsNoTracking()
            .Where(document => document.Type == typeName && document.AccessKeyHash == accessKeyHash)
            .Select(document => new { document.Id, document.AccessKey, document.ContentSha256, document.DeletedAt })
            .FirstOrDefaultAsync(cancellationToken);

        return row is null ? null : new ExistingDocument(row.Id, type, row.AccessKey, row.ContentSha256, row.DeletedAt is not null);
    }

    public async Task<AddOutcome> TryAddAsync(NewDocument document, CancellationToken cancellationToken)
    {
        var entity = document.Document;

        context.Documents.Add(new DocumentRow
        {
            Id = entity.Id,
            Type = entity.Type.ToString(),
            AccessKeyHash = entity.AccessKeyHash,
            AccessKey = entity.AccessKey.Display,
            Number = entity.Number,
            Series = entity.Series,
            IssuedAt = entity.IssuedAt,
            IssueDate = entity.IssueDate,
            IssuerDocumentHash = entity.IssuerHash,
            IssuerDocument = entity.Issuer.Display,
            IssuerUf = entity.IssuerUf.Value,
            RecipientDocumentHash = entity.RecipientHash,
            RecipientDocument = entity.Recipient?.Display,
            TotalAmount = entity.TotalAmount.Value,
            ContentSha256 = entity.ContentSha256,
            Status = entity.Status.ToString(),
            ReceivedAt = entity.ReceivedAt,
            Content = new DocumentContentRow
            {
                DocumentId = entity.Id,
                KeyId = document.Content.KeyId,
                Nonce = document.Content.Nonce,
                Ciphertext = document.Content.Ciphertext,
                Tag = document.Content.Tag,
            },
        });

        if (document.Event is { } received)
        {
            context.OutboxMessages.Add(new OutboxMessageRow
            {
                Id = Guid.CreateVersion7(),
                Type = "DocumentReceived",
                Payload = JsonSerializer.Serialize(received, DocumentReceivedEvent.JsonOptions),
                CreatedAt = entity.ReceivedAt,
            });
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);

            return AddOutcome.Added;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: UniqueViolation })
        {
            context.ChangeTracker.Clear();

            return AddOutcome.Duplicate;
        }
    }
}
