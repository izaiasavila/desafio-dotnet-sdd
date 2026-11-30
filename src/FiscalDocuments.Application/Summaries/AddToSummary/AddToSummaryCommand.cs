using FiscalDocuments.Application.Documents.Ports;
using MediatR;

namespace FiscalDocuments.Application.Summaries.AddToSummary;

/// <summary>Soma um documento no resumo do dia, uma vez só (ADR 11).</summary>
public sealed record AddToSummaryCommand(DocumentReceivedEvent Event) : IRequest<SummaryOutcome>;

/// <summary>
/// Envia o evento ao armazenamento, que registra o documento e soma juntos. Uma falha chega ao chamador, para a
/// mensagem não ser confirmada ao broker.
/// </summary>
public sealed class AddToSummaryHandler(ISummaryStore store) : IRequestHandler<AddToSummaryCommand, SummaryOutcome>
{
    public Task<SummaryOutcome> Handle(AddToSummaryCommand command, CancellationToken cancellationToken) =>
        store.AddAsync(command.Event, cancellationToken);
}
