using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.Application;

public static class DependencyInjection
{
    /// <summary>Casos de uso que só o Worker executa: precisam do broker, que a Api não registra (ADR 9).</summary>
    public static readonly string[] WorkerNamespaces =
    [
        "FiscalDocuments.Application.Outbox",
        "FiscalDocuments.Application.Summaries.AddToSummary",
    ];

    /// <summary>
    /// Registra os casos de uso. Cada processo registra só os seus, para a validação dos serviços na subida não
    /// exigir portas que ele não tem: a Api não tem o broker, e o Worker não tem o leitor de XML nem a cifra.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services, Func<Type, bool>? include = null)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);

            if (include is not null)
            {
                configuration.TypeEvaluator = include;
            }
        });
        services.AddSingleton(TimeProvider.System);

        return services;
    }

    /// <summary>Os casos de uso da Api: todos, menos os do Worker.</summary>
    public static bool IsApiUseCase(Type type) => !IsWorkerUseCase(type);

    /// <summary>Os casos de uso do Worker.</summary>
    public static bool IsWorkerUseCase(Type type) =>
        WorkerNamespaces.Any(prefix => type.Namespace?.StartsWith(prefix, StringComparison.Ordinal) == true);
}
