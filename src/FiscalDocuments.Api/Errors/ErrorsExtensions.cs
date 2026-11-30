using System.Diagnostics;

namespace FiscalDocuments.Api.Errors;

public static class ErrorsExtensions
{
    /// <summary>Formato único de erro: ProblemDetails com <c>traceId</c> e o tratamento do 500.</summary>
    public static IServiceCollection AddFiscalErrors(this IServiceCollection services)
    {
        services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context =>
                context.ProblemDetails.Extensions["traceId"] =
                    Activity.Current?.Id ?? context.HttpContext.TraceIdentifier);

        services.AddExceptionHandler<GlobalExceptionHandler>();

        return services;
    }
}
