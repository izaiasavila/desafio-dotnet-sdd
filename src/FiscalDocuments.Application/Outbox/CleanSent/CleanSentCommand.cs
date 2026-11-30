using FiscalDocuments.Application.Documents.Ports;
using MediatR;

namespace FiscalDocuments.Application.Outbox.CleanSent;

/// <summary>Apaga os eventos enviados há mais que a retenção. Devolve quantos apagou.</summary>
public sealed record CleanSentCommand(int RetentionDays) : IRequest<int>;

public sealed class CleanSentHandler(IOutboxStore store, TimeProvider clock) : IRequestHandler<CleanSentCommand, int>
{
    public Task<int> Handle(CleanSentCommand command, CancellationToken cancellationToken) =>
        store.DeleteSentBeforeAsync(clock.GetUtcNow().AddDays(-command.RetentionDays), cancellationToken);
}
