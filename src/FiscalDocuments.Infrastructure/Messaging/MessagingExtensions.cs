using FiscalDocuments.Application.Documents.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>O RabbitMQ e o outbox, registrados só pelo Worker. A Api não chama isto (arquitetura: Camadas).</summary>
public static class MessagingExtensions
{
    public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        // Validadas na subida: configuração inválida derruba o Worker antes de qualquer serviço (ADR 18, FR-023).
        services.AddOptions<MessagingSettings>().BindConfiguration(MessagingSettings.Section).ValidateOnStart();
        services.AddOptions<WorkerSettings>().BindConfiguration(WorkerSettings.Section).ValidateOnStart();
        services.AddOptions<BrokerSettings>()
            .Configure<IConfiguration>((settings, config) => settings.ConnectionString = config.GetConnectionString(RabbitMqConnection.ConnectionStringName))
            .ValidateOnStart();
        services.AddOptions<WorkerDatabaseSettings>()
            .Configure<IConfiguration>((settings, config) => settings.ConnectionString = config.GetConnectionString(DependencyInjection.ConnectionStringName))
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<MessagingSettings>, MessagingSettingsValidator>();
        services.AddSingleton<IValidateOptions<WorkerSettings>, WorkerSettingsValidator>();
        services.AddSingleton<IValidateOptions<BrokerSettings>, BrokerSettingsValidator>();
        services.AddSingleton<IValidateOptions<WorkerDatabaseSettings>, WorkerDatabaseSettingsValidator>();

        services.AddSingleton(provider =>
        {
            var messaging = configuration.GetSection(MessagingSettings.Section).Get<MessagingSettings>() ?? new MessagingSettings();
            var worker = configuration.GetSection(WorkerSettings.Section).Get<WorkerSettings>() ?? new WorkerSettings();

            return new MessagingTopology(
                messaging.Prefix ?? "documents",
                messaging.DeliveryLimit ?? 20,
                worker.Consumer.ParsedRetryDelays() ?? [10_000, 60_000, 300_000]);
        });
        services.AddSingleton<RabbitMqConnection>();
        services.AddSingleton<IEventPublisher, RabbitMqEventPublisher>();
        services.AddScoped<IOutboxStore, Persistence.OutboxStore>();
        services.AddScoped<ISummaryStore, Persistence.SummaryStore>();
        services.AddSingleton<SummaryConsumer>();
        services.AddSingleton<ReprocessErrorsRunner>();
        services.AddHealthChecks().AddCheck<RabbitMqHealthCheck>("broker", tags: [Health.HealthEndpoints.ReadyTag]);

        return services;
    }
}
