using FiscalDocuments.Application.Documents.Ports;
using MediatR;

namespace FiscalDocuments.Application.Outbox.PublishPending;

/// <summary>Publica um lote de eventos pendentes do outbox.</summary>
public sealed record PublishPendingCommand(int BatchSize) : IRequest<PublishPendingResult>;

/// <param name="Failed">O lote parou numa publicação que o broker não confirmou: há pendentes para a próxima volta.</param>
public sealed record PublishPendingResult(int Published, bool Failed);

/// <summary>
/// Publica cada evento do lote, na ordem, e marca como enviados só os que o broker confirmou (ADR 9). Na primeira
/// falha o lote para: o evento que falhou e os seguintes continuam pendentes.
/// </summary>
public sealed class PublishPendingHandler(IOutboxStore store, IEventPublisher publisher)
    : IRequestHandler<PublishPendingCommand, PublishPendingResult>
{
    public async Task<PublishPendingResult> Handle(PublishPendingCommand command, CancellationToken cancellationToken)
    {
        await using var batch = await store.ClaimPendingAsync(command.BatchSize, cancellationToken);
        var sent = new List<Guid>();
        var failed = false;

        foreach (var pending in batch.Events)
        {
            try
            {
                await publisher.PublishAsync(pending, cancellationToken);
                sent.Add(pending.Id);
            }
            catch (PublishFailedException)
            {
                failed = true;
                break;
            }
        }

        if (sent.Count > 0)
        {
            await batch.MarkSentAsync(sent, cancellationToken);
        }

        await batch.CommitAsync(cancellationToken);

        return new PublishPendingResult(sent.Count, failed);
    }
}
