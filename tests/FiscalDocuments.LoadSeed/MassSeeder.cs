using System.Diagnostics;
using System.Text;
using FiscalDocuments.Application;
using FiscalDocuments.Application.Documents.ReceiveDocument;
using FiscalDocuments.Infrastructure;
using FiscalDocuments.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.LoadSeed;

public sealed record SeedResult(int Sent, int Rejected, TimeSpan Duration);

/// <summary>
/// Grava a massa inicial pelo mesmo caso de uso do envio da API, para a cifra, o HMAC de busca, o mascaramento e a
/// transação serem os de verdade. Depois marca todos os eventos do outbox como enviados: a massa não passa pelo Worker.
/// </summary>
public static class MassSeeder
{
    public static ServiceProvider BuildServices(IConfiguration configuration)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddApplication(FiscalDocuments.Application.DependencyInjection.IsApiUseCase);
        services.AddPersistence(configuration);
        services.AddDocumentProtection(configuration);

        return services.BuildServiceProvider();
    }

    public static async Task<SeedResult> RunAsync(
        ServiceProvider services,
        int count,
        int seed,
        int parallelism,
        CancellationToken cancellationToken = default)
    {
        var clock = Stopwatch.StartNew();
        await services.ApplyMigrationsAsync();

        var sent = 0;
        var rejected = 0;

        await Parallel.ForEachAsync(
            Enumerable.Range(0, count),
            new ParallelOptions { MaxDegreeOfParallelism = parallelism, CancellationToken = cancellationToken },
            async (index, token) =>
            {
                var document = MassGenerator.Create(index, seed);

                await using var scope = services.CreateAsyncScope();
                var result = await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new ReceiveDocumentCommand(Encoding.UTF8.GetBytes(document.Xml)), token);

                if (result.IsFailure || !result.Value!.Created)
                {
                    Interlocked.Increment(ref rejected);
                }
                else
                {
                    Interlocked.Increment(ref sent);
                }
            });

        await using (var scope = services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<FiscalDocumentsDbContext>();
            await context.Database.ExecuteSqlRawAsync("UPDATE outbox_messages SET sent_at = now() WHERE sent_at IS NULL", cancellationToken);
        }

        return new SeedResult(sent, rejected, clock.Elapsed);
    }
}
