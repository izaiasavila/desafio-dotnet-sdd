using FiscalDocuments.Application.Documents.Ports;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>O RabbitMQ e o outbox, registrados só pelo Worker. A Api não chama isto (arquitetura: Camadas).</summary>
public static class MessagingExtensions
{
    public static IServiceCollection AddMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MessagingSettings>().BindConfiguration(MessagingSettings.Section);
        services.AddOptions<WorkerSettings>().BindConfiguration(WorkerSettings.Section);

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

        return services;
    }
}
