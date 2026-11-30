using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using MediatR;

namespace FiscalDocuments.Application.Documents.ListDocuments;

/// <summary>Os parâmetros da lista como chegam: texto, para a validação dizer qual está errado.</summary>
public sealed record ListDocumentsQuery(
    string? Page,
    string? PageSize,
    string? Type,
    string? IssuerUf,
    string? IssueDateFrom,
    string? IssueDateTo,
    string? Issuer,
    string? Recipient,
    string? AccessKey) : IRequest<Result<DocumentPage>>;

/// <summary>Os filtros já validados, nos tipos do Domain.</summary>
public sealed record ListDocumentsFilters(
    int Page,
    int PageSize,
    DocumentType? Type,
    string? IssuerUf,
    DateOnly? IssueDateFrom,
    DateOnly? IssueDateTo,
    CpfCnpj? Issuer,
    CpfCnpj? Recipient,
    string? AccessKey);
