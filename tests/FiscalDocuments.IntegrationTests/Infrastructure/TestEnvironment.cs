using Npgsql;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace FiscalDocuments.IntegrationTests.Infrastructure;

/// <summary>
/// Servidores usados pelos testes de integração: um PostgreSQL e um RabbitMQ.
/// Se as variáveis <c>FISCAL_TESTS_POSTGRES</c> e <c>FISCAL_TESTS_RABBITMQ</c> existem, usa os
/// servidores indicados e não toca no Docker. Senão, sobe um contêiner de cada.
/// </summary>
public static class TestEnvironment
{
    public const string PostgresVariable = "FISCAL_TESTS_POSTGRES";
    public const string RabbitMqVariable = "FISCAL_TESTS_RABBITMQ";

    private const string PostgresImage = "postgres:17.12-alpine";
    public const string RabbitMqImage = "rabbitmq:4.4.1-management-alpine";

    private static PostgreSqlContainer? _postgres;
    private static RabbitMqContainer? _rabbitMq;

    /// <summary>Conexão de administração (sem banco de teste) do PostgreSQL.</summary>
    public static string PostgresAdminConnectionString { get; private set; } = string.Empty;

    /// <summary>Verdadeiro quando o RabbitMQ dos testes é um servidor local, indicado por variável de ambiente.</summary>
    public static bool UsesLocalRabbitMq =>
        !string.IsNullOrWhiteSpace(System.Environment.GetEnvironmentVariable(RabbitMqVariable));

    /// <summary>URI AMQP do RabbitMQ dos testes.</summary>
    public static string RabbitMqUri { get; private set; } = string.Empty;

    public static async Task StartAsync()
    {
        await Task.WhenAll(StartPostgresAsync(), StartRabbitMqAsync());
    }

    public static async Task StopAsync()
    {
        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }

        if (_rabbitMq is not null)
        {
            await _rabbitMq.DisposeAsync();
        }
    }

    private static async Task StartPostgresAsync()
    {
        var local = System.Environment.GetEnvironmentVariable(PostgresVariable);
        if (!string.IsNullOrWhiteSpace(local))
        {
            PostgresAdminConnectionString = new NpgsqlConnectionStringBuilder(local) { Database = "postgres" }
                .ConnectionString;
            return;
        }

        _postgres = new PostgreSqlBuilder(PostgresImage).Build();
        await StartContainerAsync(_postgres.StartAsync(), PostgresVariable, "PostgreSQL");
        PostgresAdminConnectionString = new NpgsqlConnectionStringBuilder(_postgres.GetConnectionString())
        {
            Database = "postgres",
        }.ConnectionString;
    }

    private static async Task StartRabbitMqAsync()
    {
        var local = System.Environment.GetEnvironmentVariable(RabbitMqVariable);
        if (!string.IsNullOrWhiteSpace(local))
        {
            RabbitMqUri = local;
            return;
        }

        _rabbitMq = new RabbitMqBuilder(RabbitMqImage).Build();
        await StartContainerAsync(_rabbitMq.StartAsync(), RabbitMqVariable, "RabbitMQ");
        RabbitMqUri = _rabbitMq.GetConnectionString();
    }

    private static async Task StartContainerAsync(Task start, string variable, string name)
    {
        try
        {
            await start;
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Não foi possível subir o {name} para os testes. Inicie o Docker ou defina a variável " +
                $"de ambiente {variable} com um servidor local só dos testes (README, seção \"Sem Docker\").",
                exception);
        }
    }
}
