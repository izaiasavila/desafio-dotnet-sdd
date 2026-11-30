using System.Security.Cryptography;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Application.Documents.GetDocumentXml;

public sealed class GetDocumentXmlHandler(
    IDocumentQueries queries,
    IXmlProtector protector,
    IDocumentAuditLog audit) : IRequestHandler<GetDocumentXmlQuery, Result<byte[]>>
{
    public async Task<Result<byte[]>> Handle(GetDocumentXmlQuery query, CancellationToken cancellationToken)
    {
        var stored = await queries.FindContentAsync(query.Id, cancellationToken);

        if (stored is null)
        {
            return Result.Failure<byte[]>(DocumentErrors.NotFound);
        }

        if (stored.IsDeleted)
        {
            return Result.Failure<byte[]>(DocumentErrors.Deleted);
        }

        try
        {
            var xml = protector.Unprotect(stored.DocumentId, stored.Content);
            audit.XmlDownloaded(stored.DocumentId, query.Subject);

            return Result.Success(xml);
        }
        catch (Exception exception) when (exception is InvalidOperationException or CryptographicException)
        {
            // Só o identificador do documento e o da chave: nem o conteúdo nem a mensagem da exceção.
            audit.DecryptFailed(stored.DocumentId, stored.Content.KeyId);

            throw;
        }
    }
}
