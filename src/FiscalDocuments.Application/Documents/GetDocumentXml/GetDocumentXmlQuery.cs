using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Application.Documents.GetDocumentXml;

/// <param name="Subject">O <c>sub</c> do token de quem pede, só para o registro de acesso.</param>
public sealed record GetDocumentXmlQuery(Guid Id, string? Subject) : IRequest<Result<byte[]>>;
