namespace FiscalDocuments.Application.Results;

/// <summary>Tipo de um erro esperado de um caso de uso. Cada valor corresponde a um status HTTP só.</summary>
public enum ErrorType
{
    Validation,
    NotFound,
    Gone,
    Conflict,
    PreconditionFailed,
    Unprocessable,
    PreconditionRequired,
    TooManyRequests,
    PayloadTooLarge,
    UnsupportedMediaType,
}
