using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using MediatR;

namespace FiscalDocuments.Application.Documents.ReviewDocument;

/// <param name="IfMatch">A versão do <c>If-Match</c>: <c>null</c> se o cabeçalho faltou, vazio se veio ilegível, ou os dígitos da versão.</param>
/// <param name="Subject">O <c>sub</c> do token, só para o registro de acesso.</param>
public sealed record ReviewDocumentCommand(Guid Id, DocumentStatus Status, string? IfMatch, string? Subject)
    : IRequest<Result<DocumentDetail>>;
