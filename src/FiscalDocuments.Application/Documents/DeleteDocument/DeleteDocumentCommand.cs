using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Application.Documents.DeleteDocument;

/// <param name="IfMatch">A versão do <c>If-Match</c>: <c>null</c> se o cabeçalho faltou, vazio se veio ilegível, ou os dígitos da versão.</param>
/// <param name="Subject">O <c>sub</c> do token, só para o registro de acesso.</param>
public sealed record DeleteDocumentCommand(Guid Id, string? IfMatch, string? Subject) : IRequest<Result>;
