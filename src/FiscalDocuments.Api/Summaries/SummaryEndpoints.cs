using FiscalDocuments.Api.Authentication;
using FiscalDocuments.Api.Endpoints;
using FiscalDocuments.Api.Errors;
using FiscalDocuments.Application.Summaries.GetSummary;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace FiscalDocuments.Api.Summaries;

public sealed class SummaryEndpoints : IEndpointGroup
{
    public void Map(RouteGroupBuilder api)
    {
        api.MapGet("/summaries", GetAsync)
            .RequireScope(Scopes.Read)
            .AddEndpointFilter(new QueryParameterFilter("date", "issuerUf"))
            .WithSummary("Mostra o resumo de um dia, por tipo e UF do emitente")
            .Produces<DaySummary>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    private static async Task<IResult> GetAsync(
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken,
        [FromQuery] string? date = null,
        [FromQuery] string? issuerUf = null)
    {
        var result = await sender.Send(new GetSummaryQuery(date, issuerUf), cancellationToken);

        if (result.IsFailure)
        {
            return new ErrorResult(result.Error!);
        }

        context.Response.Headers.CacheControl = "private";

        return Results.Ok(result.Value);
    }
}
