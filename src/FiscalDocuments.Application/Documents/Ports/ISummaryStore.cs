namespace FiscalDocuments.Application.Documents.Ports;

public enum SummaryOutcome
{
    Added,
    AlreadySummed,
}

public interface ISummaryStore
{
    /// <summary>Registra o documento como somado e soma no resumo, juntos ou nenhum dos dois. Um documento já somado não soma de novo.</summary>
    Task<SummaryOutcome> AddAsync(DocumentReceivedEvent received, CancellationToken cancellationToken);
}

/// <summary>Uma linha do resumo: um dia, um tipo e uma UF do emitente.</summary>
public sealed record SummaryLine(string Type, string IssuerUf, long DocumentCount, decimal TotalAmount);

public interface IDaySummaryQueries
{
    Task<IReadOnlyList<SummaryLine>> ForDayAsync(DateOnly day, string? issuerUf, CancellationToken cancellationToken);
}
