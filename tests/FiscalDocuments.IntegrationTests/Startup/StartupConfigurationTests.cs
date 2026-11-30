using System.Diagnostics;
using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests.Startup;

public sealed class StartupConfigurationTests
{
    private const string DatabaseKey = "ConnectionStrings:FiscalDocuments";
    private const string IssuerKey = "Authentication:Schemes:Bearer:ValidIssuer";
    private const string AudienceKey = "Authentication:Schemes:Bearer:ValidAudiences:0";
    private const string AuthorityKey = "Authentication:Schemes:Bearer:Authority";

    private TestDatabase _database = null!;

    [OneTimeSetUp]
    public async Task CreateDatabaseAsync() => _database = await TestDatabase.CreateAsync();

    [OneTimeTearDown]
    public async Task DropDatabaseAsync() => await _database.DisposeAsync();

    private static string FullText(Exception exception) => exception.ToString();

    [TestCase(DatabaseKey, "", "Development", DatabaseKey)]
    [TestCase(DatabaseKey, "isto não é uma conexão", "Development", DatabaseKey)]
    [TestCase(IssuerKey, "", "Development", "Authentication:Schemes:Bearer:ValidIssuer")]
    [TestCase(AudienceKey, "", "Development", "Authentication:Schemes:Bearer:ValidAudiences")]
    [TestCase(AuthorityKey, "", "Production", AuthorityKey)]
    [TestCase(AuthorityKey, "http://sem-https.exemplo", "Production", AuthorityKey)]
    [Property("Requisito", "001/FR-012")]
    [Property("Requisito", "001/SC-005")]
    public void Configuracao_invalida_derruba_a_subida_em_ate_10_segundos_nomeando_a_chave(
        string key, string value, string environment, string expectedKey)
    {
        var configuration = new Dictionary<string, string?>
        {
            [AuthorityKey] = "https://identidade.exemplo",
            [key] = value,
        };
        using var factory = new ApiFactory(_database.ConnectionString, environment, configuration);

        var clock = Stopwatch.StartNew();
        var start = () => factory.CreateClient();
        var failure = start.Should().Throw<Exception>().Which;
        clock.Stop();

        FullText(failure).Should().Contain($"Configuração inválida: {expectedKey}");
        clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(10));
    }

    [Test]
    [Property("Requisito", "001/FR-012")]
    public void Configuracao_completa_sobe_normalmente()
    {
        using var factory = new ApiFactory(_database.ConnectionString);

        var start = () => factory.CreateClient();

        start.Should().NotThrow();
    }

    [Test]
    [Property("Requisito", "001/FR-012")]
    public void Em_producao_com_authority_https_a_api_sobe()
    {
        using var factory = new ApiFactory(
            _database.ConnectionString,
            "Production",
            new Dictionary<string, string?> { [AuthorityKey] = "https://identidade.exemplo" });

        var start = () => factory.CreateClient();

        start.Should().NotThrow();
    }
}
