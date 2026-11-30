using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Application.Documents.ListDocuments;

public sealed class ListDocumentsHandler(IIdentityHasher hasher, IDocumentQueries queries)
    : IRequestHandler<ListDocumentsQuery, Result<DocumentPage>>
{
    public async Task<Result<DocumentPage>> Handle(ListDocumentsQuery query, CancellationToken cancellationToken)
    {
        var (filters, errors) = ListDocumentsQueryValidator.Validate(query);

        if (filters is null)
        {
            return Result.Failure<DocumentPage>(new Error(
                ErrorType.Validation,
                "consulta.parametro_invalido",
                "Há parâmetros da consulta fora do formato.",
                errors));
        }

        var criteria = new ListCriteria(
            filters.Page,
            filters.PageSize,
            filters.Type,
            filters.IssuerUf,
            filters.IssueDateFrom,
            filters.IssueDateTo,
            filters.Issuer is { } issuer ? hasher.HashParty(issuer.Value) : null,
            filters.Recipient is { } recipient ? hasher.HashParty(recipient.Value) : null,
            filters.AccessKey is { } key ? hasher.HashAccessKey(key) : null);

        return Result.Success(await queries.ListAsync(criteria, cancellationToken));
    }
}
