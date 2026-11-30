using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Infrastructure.Logging;
using FiscalDocuments.Infrastructure.Persistence;
using FiscalDocuments.Infrastructure.Security;
using FiscalDocuments.Infrastructure.Xml;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace FiscalDocuments.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "FiscalDocuments";

    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FiscalDocumentsDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString(ConnectionStringName)));

        services.AddScoped<IDocumentStore, DocumentStore>();
        services.AddScoped<IDocumentQueries, DocumentQueries>();
        services.AddScoped<IDaySummaryQueries, DaySummaryQueries>();
        services.AddScoped<IDocumentCommands, DocumentCommands>();
        services.AddSingleton<IDocumentAuditLog, DocumentAuditLog>();
        services.AddSingleton<IFiscalXmlReader, FiscalXmlReader>();

        return services;
    }

    /// <summary>Registra a cifra do XML e o valor de busca, com as chaves da seção <c>Encryption</c>.</summary>
    public static IServiceCollection AddDocumentProtection(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EncryptionSettings>(configuration.GetSection(EncryptionSettings.Section));
        services.AddSingleton<IXmlProtector, AesGcmXmlProtector>();
        services.AddSingleton<IIdentityHasher, HmacIdentityHasher>();

        return services;
    }

    /// <summary>Chave do lock consultivo que serializa a aplicação das migrations entre instâncias.</summary>
    private const long MigrationLockKey = 0x4644_4D49_4752_0001;

    /// <summary>
    /// Aplica as migrations pendentes. O lock do EF Core não cobre o intervalo entre uma migration e a
    /// seguinte, então, com mais de uma migration, uma segunda instância poderia reaplicar a última.
    /// Um lock consultivo do banco, tomado antes e solto depois de todas, faz cada migration valer uma vez só.
    /// </summary>
    public static async Task ApplyMigrationsAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<FiscalDocumentsDbContext>();

        await using var lockConnection = new NpgsqlConnection(context.Database.GetConnectionString());
        await lockConnection.OpenAsync();
        await RunLockCommandAsync(lockConnection, "SELECT pg_advisory_lock(@key)");

        try
        {
            await context.Database.MigrateAsync();
        }
        finally
        {
            // A conexão volta ao pool sem fechar a sessão, então o lock precisa ser solto de forma explícita.
            await RunLockCommandAsync(lockConnection, "SELECT pg_advisory_unlock(@key)");
        }
    }

    private static async Task RunLockCommandAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue("key", MigrationLockKey);
        await command.ExecuteNonQueryAsync();
    }
}
