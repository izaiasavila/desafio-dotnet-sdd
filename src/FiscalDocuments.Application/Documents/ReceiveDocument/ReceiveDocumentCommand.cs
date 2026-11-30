using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Application.Documents.ReceiveDocument;

/// <summary>Recebe os bytes de um XML fiscal para guardar.</summary>
public sealed record ReceiveDocumentCommand(byte[] Content) : IRequest<Result<ReceiveDocumentResult>>;

/// <param name="AccessKey">A chave de acesso na forma de exibição, mascarada quando contém CPF.</param>
/// <param name="Created"><c>true</c> quando o documento é novo; <c>false</c> no reenvio do mesmo arquivo.</param>
public sealed record ReceiveDocumentResult(Guid Id, string Type, string AccessKey, bool Created);
