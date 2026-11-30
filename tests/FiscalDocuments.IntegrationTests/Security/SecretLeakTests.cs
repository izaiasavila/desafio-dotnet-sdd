using FiscalDocuments.Api.Authentication;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.IntegrationTests.Probes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FiscalDocuments.IntegrationTests.Security;

public sealed class SecretLeakTests
{
    private const string SecretPassword = "senha-super-secreta";

    [Test]
    [Property("Requisito", "001/FR-013")]
    public async Task Token_invalido_nao_aparece_em_log_nem_na_resposta()
    {
        var logs = new CapturingLoggerProvider();
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(
            database.ConnectionString,
            configureServices: services =>
            {
                ProbeSetup.Register(services);
                services.AddLogging(builder => builder.AddProvider(logs).SetMinimumLevel(LogLevel.Trace));
            });
        using var client = factory.CreateClient();

        var tokens = new[]
        {
            TestTokens.Expired(Scopes.Read),
            TestTokens.BadSignature(Scopes.Read),
            TestTokens.WrongAudience(Scopes.Read),
            TestTokens.WithScopes(Scopes.Write),
        };

        foreach (var token in tokens)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, "/api/probe/read");
            request.Headers.Authorization = new("Bearer", token);
            using var response = await client.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            body.Should().NotContain(token);
            logs.Entries.Should().NotContain(entry => entry.Contains(token) || entry.Contains(token.Split('.')[2]));
        }

        logs.Entries.Should().NotBeEmpty("o teste precisa ter capturado algum log para valer");
    }

    [Test]
    [Property("Requisito", "001/FR-013")]
    public async Task Configuracao_invalida_nao_mostra_o_valor_nem_a_senha_na_mensagem_nem_no_log()
    {
        var logs = new CapturingLoggerProvider();
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(
            database.ConnectionString,
            configuration: new Dictionary<string, string?>
            {
                ["ConnectionStrings:FiscalDocuments"] = $"Password={SecretPassword};Host=",
            },
            configureServices: services => services.AddLogging(builder => builder.AddProvider(logs)));

        var start = () => factory.CreateClient();
        var failure = start.Should().Throw<Exception>().Which;

        failure.ToString().Should().Contain("Configuração inválida: ConnectionStrings:FiscalDocuments");
        failure.ToString().Should().NotContain(SecretPassword);
        logs.Entries.Should().NotContain(entry => entry.Contains(SecretPassword));
    }
}
