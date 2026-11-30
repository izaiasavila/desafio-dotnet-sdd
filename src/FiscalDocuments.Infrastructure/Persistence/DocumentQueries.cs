using System.Globalization;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

/// <summary>
/// Leitura dos documentos. Tudo sai das colunas de exibição (CPF e chave já mascarados) e nada é rastreado:
/// esta classe não tem como devolver um CPF inteiro.
/// </summary>
public sealed class DocumentQueries(FiscalDocumentsDbContext context) : IDocumentQueries
{
    public async Task<DocumentPage> ListAsync(ListCriteria criteria, CancellationToken cancellationToken)
    {
        var query = context.Documents.AsNoTracking().Where(document => document.DeletedAt == null);

        if (criteria.Type is { } type)
        {
            var typeName = type.ToString();
            query = query.Where(document => document.Type == typeName);
        }

        if (criteria.IssuerUf is { } uf)
        {
            query = query.Where(document => document.IssuerUf == uf);
        }

        if (criteria.IssueDateFrom is { } from)
        {
            query = query.Where(document => document.IssueDate >= from);
        }

        if (criteria.IssueDateTo is { } to)
        {
            query = query.Where(document => document.IssueDate <= to);
        }

        if (criteria.IssuerHash is { } issuerHash)
        {
            query = query.Where(document => document.IssuerDocumentHash == issuerHash);
        }

        if (criteria.RecipientHash is { } recipientHash)
        {
            query = query.Where(document => document.RecipientDocumentHash == recipientHash);
        }

        if (criteria.AccessKeyHash is { } keyHash)
        {
            query = query.Where(document => document.AccessKeyHash == keyHash);
        }

        var total = await query.LongCountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(document => document.IssuedAt)
            .ThenByDescending(document => document.Id)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        var pages = (int)Math.Ceiling(total / (double)criteria.PageSize);

        return new DocumentPage([.. rows.Select(ToSummary)], criteria.Page, criteria.PageSize, total, pages);
    }

    public async Task<DocumentDetail?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await context.Documents.AsNoTracking().FirstOrDefaultAsync(document => document.Id == id, cancellationToken);

        return row is null ? null : ToDetail(row);
    }

    public async Task<StoredContent?> FindContentAsync(Guid id, CancellationToken cancellationToken)
    {
        var row = await context.Documents.AsNoTracking()
            .Where(document => document.Id == id)
            .Select(document => new { document.DeletedAt, document.Content })
            .FirstOrDefaultAsync(cancellationToken);

        if (row?.Content is not { } content)
        {
            return null;
        }

        return new StoredContent(
            id,
            row.DeletedAt is not null,
            new ProtectedContent(content.KeyId, content.Nonce, content.Ciphertext, content.Tag));
    }

    internal static DocumentDetail ToDetail(DocumentRow row) =>
        new(ToSummary(row), row.UpdatedAt, row.DeletedAt is not null, row.Version.ToString(CultureInfo.InvariantCulture));

    private static DocumentSummary ToSummary(DocumentRow row) => new(
        row.Id,
        row.Type,
        row.AccessKey,
        row.Number,
        row.Series,
        row.IssuedAt,
        row.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        row.IssuerDocument,
        row.IssuerUf,
        row.RecipientDocument,
        row.TotalAmount,
        row.Status,
        row.ReceivedAt);
}
