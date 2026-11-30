using FiscalDocuments.Application.Results;

namespace FiscalDocuments.Api.Errors;

/// <summary>O único lugar que traduz um erro esperado de caso de uso em resposta HTTP (ADR 5, ADR 16).</summary>
public static class ResultHttpMapping
{
    public static int StatusFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.Gone => StatusCodes.Status410Gone,
        ErrorType.PreconditionFailed => StatusCodes.Status412PreconditionFailed,
        ErrorType.Unprocessable => StatusCodes.Status422UnprocessableEntity,
        ErrorType.PreconditionRequired => StatusCodes.Status428PreconditionRequired,
        ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Tipo de erro sem status HTTP."),
    };

    public static IResult ToHttpResult(this Result result) =>
        result.IsSuccess ? Results.Ok() : new ErrorResult(result.Error!);

    public static IResult ToHttpResult<TValue>(this Result<TValue> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : new ErrorResult(result.Error!);
}
