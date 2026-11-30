using FiscalDocuments.Application.Results;
using Microsoft.AspNetCore.Mvc;

namespace FiscalDocuments.Api.Errors;

/// <summary>Escreve um erro esperado como ProblemDetails, pelo mesmo serviço que formata os demais erros.</summary>
internal sealed class ErrorResult(Error error) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var status = ResultHttpMapping.StatusFor(error.Type);
        httpContext.Response.StatusCode = status;

        ProblemDetails problem = error.Fields is null
            ? new ProblemDetails { Status = status, Detail = error.Message }
            : new HttpValidationProblemDetails(
                error.Fields.ToDictionary(field => field.Key, field => field.Value))
            {
                Status = status,
                Detail = error.Message,
            };

        problem.Extensions["code"] = error.Code;

        var service = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await service.WriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem });
    }
}
