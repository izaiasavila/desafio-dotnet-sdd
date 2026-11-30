using System.Globalization;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using MediatR;

namespace FiscalDocuments.Application.Summaries.GetSummary;

/// <summary>O resumo de um dia, com o filtro opcional da UF do emitente. Os parâmetros chegam como texto.</summary>
public sealed record GetSummaryQuery(string? Date, string? IssuerUf) : IRequest<Result<DaySummary>>;

/// <summary>O dia consultado, o total do dia e uma linha por tipo e UF.</summary>
public sealed record DaySummary(string Date, long TotalCount, decimal TotalAmount, IReadOnlyList<SummaryLine> Items);

public sealed class GetSummaryHandler(IDaySummaryQueries queries) : IRequestHandler<GetSummaryQuery, Result<DaySummary>>
{
    public async Task<Result<DaySummary>> Handle(GetSummaryQuery query, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        var validDate = query.Date is { Length: 10 }
            && DateOnly.TryParseExact(query.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

        if (!validDate)
        {
            errors["date"] = ["Parâmetro date obrigatório no formato AAAA-MM-DD."];
        }

        if (query.IssuerUf is not null && !Uf.TryCreate(query.IssuerUf, allowForeign: false, out _))
        {
            errors["issuerUf"] = ["Parâmetro issuerUf fora do formato (uma das 27 UFs)."];
        }

        if (errors.Count > 0)
        {
            return Result.Failure<DaySummary>(new Error(
                ErrorType.Validation,
                "consulta.parametro_invalido",
                "Há parâmetros da consulta fora do formato.",
                errors));
        }

        var day = DateOnly.ParseExact(query.Date!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var lines = await queries.ForDayAsync(day, query.IssuerUf, cancellationToken);

        return Result.Success(new DaySummary(query.Date!, lines.Sum(line => line.DocumentCount), lines.Sum(line => line.TotalAmount), lines));
    }
}
