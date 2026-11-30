using FiscalDocuments.Api.Errors;
using FiscalDocuments.Application.Results;

namespace FiscalDocuments.Api.Endpoints;

/// <summary>
/// Recusa a consulta que traz um parâmetro fora do contrato (ADR 22). A resposta não repete o nome nem o valor, porque
/// um nome colado por engano pode ser um CPF. A comparação não diferencia caixa, como o binding do ASP.NET.
/// </summary>
internal sealed class QueryParameterFilter(params string[] allowed) : IEndpointFilter
{
    private readonly HashSet<string> _allowed = new(allowed, StringComparer.OrdinalIgnoreCase);

    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var unknown = context.HttpContext.Request.Query.Keys.Any(name => !_allowed.Contains(name));

        return unknown
            ? ValueTask.FromResult<object?>(new ErrorResult(new Error(
                ErrorType.Validation,
                "consulta.parametro_desconhecido",
                "A consulta traz um parâmetro que o contrato não tem.")))
            : next(context);
    }
}
