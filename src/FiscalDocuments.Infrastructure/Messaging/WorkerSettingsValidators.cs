using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace FiscalDocuments.Infrastructure.Messaging;

/// <summary>A conexão com o RabbitMQ, lida de <c>ConnectionStrings:RabbitMq</c>.</summary>
public sealed class BrokerSettings
{
    public const string Key = "ConnectionStrings:RabbitMq";

    public string? ConnectionString { get; set; }
}

/// <summary>A conexão com o banco do Worker, lida de <c>ConnectionStrings:FiscalDocuments</c>.</summary>
public sealed class WorkerDatabaseSettings
{
    public const string Key = "ConnectionStrings:FiscalDocuments";

    public string? ConnectionString { get; set; }
}

internal static class ConfigurationMessages
{
    public static ValidateOptionsResult Fail(string key, string rule) => ValidateOptionsResult.Fail($"Configuração inválida: {key}: {rule}");

    public static bool InRange(int? value, int minimum, int maximum) => value is { } number && number >= minimum && number <= maximum;
}

/// <summary>Confere só o formato da URI: o broker fora do ar não é configuração inválida (FR-023). Nunca mostra o valor.</summary>
public sealed class BrokerSettingsValidator : IValidateOptions<BrokerSettings>
{
    public ValidateOptionsResult Validate(string? name, BrokerSettings options)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return ConfigurationMessages.Fail(BrokerSettings.Key, "ausente");
        }

        return Uri.TryCreate(options.ConnectionString, UriKind.Absolute, out var uri) && uri.Scheme is "amqp" or "amqps"
            ? ValidateOptionsResult.Success
            : ConfigurationMessages.Fail(BrokerSettings.Key, "deve ser uma URI amqp ou amqps");
    }
}

public sealed class WorkerDatabaseSettingsValidator : IValidateOptions<WorkerDatabaseSettings>
{
    public ValidateOptionsResult Validate(string? name, WorkerDatabaseSettings options)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return ConfigurationMessages.Fail(WorkerDatabaseSettings.Key, "ausente");
        }

        try
        {
            return string.IsNullOrWhiteSpace(new NpgsqlConnectionStringBuilder(options.ConnectionString).Host)
                ? ConfigurationMessages.Fail(WorkerDatabaseSettings.Key, "formato inválido")
                : ValidateOptionsResult.Success;
        }
        catch (ArgumentException)
        {
            return ConfigurationMessages.Fail(WorkerDatabaseSettings.Key, "formato inválido");
        }
    }
}

public sealed partial class MessagingSettingsValidator : IValidateOptions<MessagingSettings>
{
    [GeneratedRegex("^[a-z0-9.-]{1,40}$")]
    private static partial Regex PrefixPattern();

    public ValidateOptionsResult Validate(string? name, MessagingSettings options)
    {
        if (options.Prefix is null || !PrefixPattern().IsMatch(options.Prefix))
        {
            return ConfigurationMessages.Fail("Messaging:Prefix", "deve ter de 1 a 40 letras minúsculas, dígitos, pontos ou hifens");
        }

        return ConfigurationMessages.InRange(options.DeliveryLimit, 2, 1000)
            ? ValidateOptionsResult.Success
            : ConfigurationMessages.Fail("Messaging:DeliveryLimit", "deve ser um inteiro de 2 a 1000");
    }
}

public sealed class WorkerSettingsValidator : IValidateOptions<WorkerSettings>
{
    public const string DelaysRule = "deve ser uma lista crescente de 1 a 10 valores entre 100 e 86400000";

    public ValidateOptionsResult Validate(string? name, WorkerSettings options)
    {
        if (!ConfigurationMessages.InRange(options.Health.Port, 1, 65535))
        {
            return ConfigurationMessages.Fail("Worker:Health:Port", "deve ser um inteiro de 1 a 65535");
        }

        if (!ConfigurationMessages.InRange(options.Outbox.BatchSize, 1, 1000))
        {
            return ConfigurationMessages.Fail("Worker:Outbox:BatchSize", "deve ser um inteiro de 1 a 1000");
        }

        if (!ConfigurationMessages.InRange(options.Outbox.PollIntervalMilliseconds, 100, 600_000))
        {
            return ConfigurationMessages.Fail("Worker:Outbox:PollIntervalMilliseconds", "deve ser um inteiro de 100 a 600000");
        }

        if (!ConfigurationMessages.InRange(options.Outbox.RetentionDays, 1, 3650))
        {
            return ConfigurationMessages.Fail("Worker:Outbox:RetentionDays", "deve ser um inteiro de 1 a 3650");
        }

        if (!ConfigurationMessages.InRange(options.Consumer.Prefetch, 1, 1000))
        {
            return ConfigurationMessages.Fail("Worker:Consumer:Prefetch", "deve ser um inteiro de 1 a 1000");
        }

        var delays = options.Consumer.ParsedRetryDelays();
        var valid = delays is { Count: >= 1 and <= 10 }
            && delays.All(delay => delay is >= 100 and <= 86_400_000)
            && delays.Zip(delays.Skip(1)).All(pair => pair.First < pair.Second);

        return valid ? ValidateOptionsResult.Success : ConfigurationMessages.Fail("Worker:Consumer:RetryDelaysMilliseconds", DelaysRule);
    }
}
