using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.IntegrationTests.Probes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Environment;

public sealed class TestEnvironmentTests
{
    private const string DevelopmentDatabase = "fiscal_documents";

    [Test]
    [Property("Requisito", "001/FR-016")]
    public async Task O_banco_de_cada_teste_e_proprio_e_nunca_o_de_desenvolvimento()
    {
        await using var first = await TestDatabase.CreateAsync();
        await using var second = await TestDatabase.CreateAsync();

        first.Name.Should().StartWith(TestDatabase.NamePrefix).And.NotBe(DevelopmentDatabase);
        second.Name.Should().StartWith(TestDatabase.NamePrefix);
        first.Name.Should().NotBe(second.Name);
        new NpgsqlConnectionStringBuilder(first.ConnectionString).Database.Should().Be(first.Name);
    }

    [Test]
    [Property("Requisito", "001/FR-016")]
    public async Task A_api_dos_testes_usa_o_banco_do_teste_e_a_chave_de_assinatura_nao_vem_da_configuracao()
    {
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(database.ConnectionString, configureServices: services => ProbeSetup.Register(services));
        using var client = factory.CreateClient();
        var configuration = (IConfigurationRoot)factory.Services.GetRequiredService<IConfiguration>();

        configuration.GetConnectionString("FiscalDocuments").Should().Be(database.ConnectionString);

        var signingKey = Convert.ToBase64String(TestTokens.SigningKey.Key);
        configuration.AsEnumerable().Select(entry => entry.Value).Should().NotContain(
            value => value != null && value.Contains(signingKey, StringComparison.Ordinal));
    }

    [Test]
    [Property("Requisito", "001/FR-016")]
    public async Task A_configuracao_dos_testes_nao_le_user_secrets()
    {
        await using var database = await TestDatabase.CreateAsync();
        using var factory = new ApiFactory(database.ConnectionString);
        using var client = factory.CreateClient();
        var configuration = (IConfigurationRoot)factory.Services.GetRequiredService<IConfiguration>();

        configuration.Providers.Select(provider => provider.ToString())
            .Should().NotContain(description => description!.Contains("secrets.json", StringComparison.OrdinalIgnoreCase));
    }
}
