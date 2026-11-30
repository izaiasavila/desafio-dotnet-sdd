using Microsoft.Extensions.Options;
using Npgsql;

namespace FiscalDocuments.Api.Configuration;

/// <summary>Confere a string de conexão. A mensagem cita a chave e a regra, nunca o valor.</summary>
public sealed class DatabaseSettingsValidator : IValidateOptions<DatabaseSettings>
{
    public ValidateOptionsResult Validate(string? name, DatabaseSettings options)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return ValidateOptionsResult.Fail($"Configuração inválida: {DatabaseSettings.Key}: ausente");
        }

        return IsAccepted(options.ConnectionString)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"Configuração inválida: {DatabaseSettings.Key}: formato inválido");
    }

    private static bool IsAccepted(string connectionString)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(new NpgsqlConnectionStringBuilder(connectionString).Host);
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
