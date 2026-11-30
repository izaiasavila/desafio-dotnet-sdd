using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Application.Documents.DeleteDocument;

public sealed class DeleteDocumentHandler(IDocumentCommands commands, IDocumentAuditLog audit)
    : IRequestHandler<DeleteDocumentCommand, Result>
{
    public async Task<Result> Handle(DeleteDocumentCommand command, CancellationToken cancellationToken)
    {
        var outcome = await commands.DeleteAsync(command.Id, command.IfMatch, cancellationToken);

        switch (outcome)
        {
            case DeleteOutcome.NotFound:
                return Result.Failure(DocumentErrors.NotFound);
            case DeleteOutcome.Stale:
                return Result.Failure(DocumentErrors.StaleVersion);
            case DeleteOutcome.Deleted:
                audit.Deleted(command.Id, command.Subject);
                break;
        }

        return Result.Success();
    }
}
