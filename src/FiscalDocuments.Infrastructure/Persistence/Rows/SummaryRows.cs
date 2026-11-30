namespace FiscalDocuments.Infrastructure.Persistence.Rows;

/// <summary>A linha da tabela <c>daily_summaries</c>: um dia, um tipo e uma UF do emitente.</summary>
public sealed class DailySummaryRow
{
    public DateOnly Day { get; set; }

    public string Type { get; set; } = string.Empty;

    public string IssuerUf { get; set; } = string.Empty;

    public long DocumentCount { get; set; }

    public decimal TotalAmount { get; set; }
}

/// <summary>A linha da tabela <c>summarized_documents</c>: só o identificador de um documento já somado.</summary>
public sealed class SummarizedDocumentRow
{
    public Guid DocumentId { get; set; }
}
