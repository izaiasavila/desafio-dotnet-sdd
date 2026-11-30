using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using MediatR;

namespace FiscalDocuments.Application.Documents.ReviewDocument;

/// <summary>
/// Altera o status. Ordem das verificações (research.md R6): versão ausente (428), documento (404, 410),
/// versão (412), transição (422), e por fim o conflito que só a gravação enxerga (412).
/// </summary>
public sealed class ReviewDocumentHandler(IDocumentQueries queries, IDocumentCommands commands, IDocumentAuditLog audit)
    : IRequestHandler<ReviewDocumentCommand, Result<DocumentDetail>>
{
    public async Task<Result<DocumentDetail>> Handle(ReviewDocumentCommand command, CancellationToken cancellationToken)
    {
        if (command.IfMatch is null)
        {
            return Result.Failure<DocumentDetail>(new Error(
                ErrorType.PreconditionRequired,
                "documento.versao_obrigatoria",
                "Informe a versão do documento no cabeçalho If-Match."));
        }

        var detail = await queries.FindAsync(command.Id, cancellationToken);

        if (detail is null)
        {
            return Result.Failure<DocumentDetail>(DocumentErrors.NotFound);
        }

        if (detail.IsDeleted)
        {
            return Result.Failure<DocumentDetail>(DocumentErrors.Deleted);
        }

        if (command.IfMatch != detail.Version)
        {
            return Result.Failure<DocumentDetail>(DocumentErrors.StaleVersion);
        }

        var current = Enum.Parse<DocumentStatus>(detail.Summary.Status);

        if (!DocumentStatusTransition.IsAllowed(current, command.Status))
        {
            return Result.Failure<DocumentDetail>(new Error(
                ErrorType.Unprocessable,
                "documento.transicao_invalida",
                "A única mudança de status aceita é de Received para Reviewed."));
        }

        var (outcome, updated) = await commands.ReviewAsync(command.Id, detail.Version, cancellationToken);

        if (outcome == ReviewOutcome.Stale)
        {
            return Result.Failure<DocumentDetail>(DocumentErrors.StaleVersion);
        }

        audit.StatusReviewed(command.Id, command.Subject);

        return Result.Success(updated!);
    }
}
