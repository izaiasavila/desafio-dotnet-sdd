using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Documents.Ports;

/// <summary>Um documento como a lista e o detalhe o mostram: CPF e chave já na forma de exibição.</summary>
public sealed record DocumentSummary(
    Guid Id,
    string Type,
    string AccessKey,
    string Number,
    string Series,
    DateTimeOffset IssuedAt,
    string IssueDate,
    string IssuerDocument,
    string IssuerUf,
    string? RecipientDocument,
    decimal TotalAmount,
    string Status,
    DateTimeOffset ReceivedAt);

/// <summary>O detalhe: o resumo, a data de alteração e a versão lida do documento.</summary>
public sealed record DocumentDetail(DocumentSummary Summary, DateTimeOffset? UpdatedAt, bool IsDeleted, string Version);

public sealed record DocumentPage(IReadOnlyList<DocumentSummary> Items, int Page, int PageSize, long TotalItems, int TotalPages);

/// <summary>Os filtros em valor de busca: o armazenamento não conhece CPF, CNPJ nem chave em claro.</summary>
public sealed record ListCriteria(
    int Page,
    int PageSize,
    DocumentType? Type,
    string? IssuerUf,
    DateOnly? IssueDateFrom,
    DateOnly? IssueDateTo,
    byte[]? IssuerHash,
    byte[]? RecipientHash,
    byte[]? AccessKeyHash);

/// <summary>O conteúdo cifrado de um documento e se ele foi excluído.</summary>
public sealed record StoredContent(Guid DocumentId, bool IsDeleted, ProtectedContent Content);

public interface IDocumentQueries
{
    Task<DocumentPage> ListAsync(ListCriteria criteria, CancellationToken cancellationToken);

    Task<DocumentDetail?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<StoredContent?> FindContentAsync(Guid id, CancellationToken cancellationToken);
}
