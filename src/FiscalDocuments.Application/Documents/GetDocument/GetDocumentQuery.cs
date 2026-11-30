using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Application.Documents.GetDocument;

public sealed record GetDocumentQuery(Guid Id) : IRequest<Result<DocumentDetail>>;
