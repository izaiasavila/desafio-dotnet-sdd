using FiscalDocuments.Application.Documents.Ports;
using Microsoft.Extensions.Logging;

namespace FiscalDocuments.Infrastructure.Logging;

public sealed partial class DocumentAuditLog(ILogger<DocumentAuditLog> logger) : IDocumentAuditLog
{
    public void XmlDownloaded(Guid documentId, string? subject) => LogXmlDownloaded(logger, documentId, subject ?? "sem-sub");

    public void StatusReviewed(Guid documentId, string? subject) => LogStatusReviewed(logger, documentId, subject ?? "sem-sub");

    public void Deleted(Guid documentId, string? subject) => LogDeleted(logger, documentId, subject ?? "sem-sub");

    public void DecryptFailed(Guid documentId, string keyId) => LogDecryptFailed(logger, documentId, keyId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Caso de uso DownloadXml: documento {DocumentId} baixado por {Subject}.")]
    private static partial void LogXmlDownloaded(ILogger logger, Guid documentId, string subject);

    [LoggerMessage(Level = LogLevel.Information, Message = "Caso de uso ReviewDocument: documento {DocumentId} revisado por {Subject}.")]
    private static partial void LogStatusReviewed(ILogger logger, Guid documentId, string subject);

    [LoggerMessage(Level = LogLevel.Information, Message = "Caso de uso DeleteDocument: documento {DocumentId} excluído por {Subject}.")]
    private static partial void LogDeleted(ILogger logger, Guid documentId, string subject);

    [LoggerMessage(Level = LogLevel.Error, Message = "Falha ao decifrar o documento {DocumentId} com a chave {KeyId}.")]
    private static partial void LogDecryptFailed(ILogger logger, Guid documentId, string keyId);
}
