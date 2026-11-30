using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.IntegrationTests.Probes;

/// <summary>Caso de uso de prova: devolve uma falha do tipo pedido, para provar o mapeamento de erros.</summary>
public sealed record ProbeErrorCommand(ErrorType Type) : IRequest<Result>;

public sealed class ProbeErrorHandler : IRequestHandler<ProbeErrorCommand, Result>
{
    public Task<Result> Handle(ProbeErrorCommand request, CancellationToken cancellationToken)
    {
        var fields = request.Type == ErrorType.Validation
            ? new Dictionary<string, string[]> { ["pageSize"] = ["Deve estar entre 1 e 100."] }
            : null;

        var error = new Error(request.Type, $"prova.{request.Type}", $"Erro de prova: {request.Type}.", fields);

        return Task.FromResult(Result.Failure(error));
    }
}
