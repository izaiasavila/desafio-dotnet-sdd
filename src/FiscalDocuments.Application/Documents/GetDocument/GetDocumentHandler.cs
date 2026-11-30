using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Application.Documents.GetDocument;

public sealed class GetDocumentHandler(IDocumentQueries queries) : IRequestHandler<GetDocumentQuery, Result<DocumentDetail>>
{
    public async Task<Result<DocumentDetail>> Handle(GetDocumentQuery query, CancellationToken cancellationToken)
    {
        var detail = await queries.FindAsync(query.Id, cancellationToken);

        return detail switch
        {
            null => Result.Failure<DocumentDetail>(DocumentErrors.NotFound),
            { IsDeleted: true } => Result.Failure<DocumentDetail>(DocumentErrors.Deleted),
            _ => Result.Success(detail),
        };
    }
}
