using FiscalDocuments.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "FiscalDocuments";

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FiscalDocumentsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

        return services;
    }

    /// <summary>
    /// Aplica as migrations pendentes. O EF Core pega um lock do banco antes de migrar, então
    /// dois processos subindo juntos aplicam cada migration uma vez só.
    /// </summary>
    public static async Task ApplyMigrationsAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FiscalDocumentsDbContext>();

        await context.Database.MigrateAsync();
    }
}
