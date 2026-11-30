using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Documents.Ports;

/// <summary>Um documento já gravado, o bastante para decidir entre reenvio e conflito.</summary>
public sealed record ExistingDocument(Guid Id, DocumentType Type, string AccessKeyDisplay, byte[] ContentSha256, bool IsDeleted = false);

/// <summary>O que se grava junto, numa só transação: o documento, o conteúdo cifrado e o evento.</summary>
public sealed record NewDocument(Document Document, ProtectedContent Content, DocumentReceivedEvent? Event = null);

public enum AddOutcome
{
    Added,
    Duplicate,
}

public interface IDocumentStore
{
    Task<ExistingDocument?> FindAsync(DocumentType type, byte[] accessKeyHash, CancellationToken cancellationToken);

    /// <summary>Grava tudo ou nada. Se outro envio ganhou a disputa pela mesma chave, devolve <see cref="AddOutcome.Duplicate"/>.</summary>
    Task<AddOutcome> TryAddAsync(NewDocument document, CancellationToken cancellationToken);
}
