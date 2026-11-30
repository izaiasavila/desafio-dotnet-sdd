namespace FiscalDocuments.Application.Documents.Ports;

/// <summary>
/// O registro de acesso aos documentos. Só identificadores, o caso de uso e o <c>sub</c> de quem pediu: nunca
/// XML, chave de acesso, CPF, CNPJ, nome nem valor de filtro (arquitetura: Segurança, FR-021 e FR-027).
/// </summary>
public interface IDocumentAuditLog
{
    void XmlDownloaded(Guid documentId, string? subject);

    void StatusReviewed(Guid documentId, string? subject);

    void Deleted(Guid documentId, string? subject);

    void DecryptFailed(Guid documentId, string keyId);
}
