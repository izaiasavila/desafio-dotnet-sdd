using FiscalDocuments.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Api.Configuration;

public static class ConfigurationExtensions
{
    /// <summary>Registra as opções do banco e do token, com os validadores.</summary>
    public static IServiceCollection AddFiscalConfiguration(this IServiceCollection services)
    {
        services.AddOptions<DatabaseSettings>()
            .Configure<IConfiguration>((settings, configuration) =>
                settings.ConnectionString = configuration.GetConnectionString("FiscalDocuments"));
        services.AddSingleton<IValidateOptions<DatabaseSettings>, DatabaseSettingsValidator>();

        services.AddOptions<BearerSettings>().BindConfiguration(BearerSettings.Section);
        services.AddSingleton<IValidateOptions<BearerSettings>, BearerSettingsValidator>();

        services.AddSingleton<IValidateOptions<EncryptionSettings>, EncryptionSettingsValidator>();

        return services;
    }

    /// <summary>
    /// Lê as opções agora, antes de qualquer outro passo da subida. Uma configuração inválida
    /// derruba o processo aqui, com a mensagem que nomeia a chave, e nada é atendido.
    /// </summary>
    public static void ValidateFiscalConfiguration(this IServiceProvider services)
    {
        _ = services.GetRequiredService<IOptions<DatabaseSettings>>().Value;
        _ = services.GetRequiredService<IOptions<BearerSettings>>().Value;
        _ = services.GetRequiredService<IOptions<RateLimitSettings>>().Value;
        _ = services.GetRequiredService<IOptions<EncryptionSettings>>().Value;
    }
}
