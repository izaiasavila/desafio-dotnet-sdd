using FiscalDocuments.Api.Configuration;
using Microsoft.Extensions.Hosting;
using NSubstitute;

namespace FiscalDocuments.UnitTests.Configuration;

public sealed class SettingsValidatorTests
{
    private const string DatabaseKey = "ConnectionStrings:FiscalDocuments";
    private const string IssuerKey = "Authentication:Schemes:Bearer:ValidIssuer";
    private const string AudiencesKey = "Authentication:Schemes:Bearer:ValidAudiences";
    private const string AuthorityKey = "Authentication:Schemes:Bearer:Authority";

    private static BearerSettingsValidator BearerValidator(string environment)
    {
        var host = Substitute.For<IHostEnvironment>();
        host.EnvironmentName.Returns(environment);
        return new BearerSettingsValidator(host);
    }

    private static BearerSettings ValidBearer() => new()
    {
        ValidIssuer = "https://emissor.exemplo",
        ValidAudiences = ["fiscal-documents"],
        Authority = "https://identidade.exemplo",
    };

    [Test]
    [Property("Requisito", "001/FR-012")]
    public void Banco_com_string_de_conexao_valida_passa()
    {
        var result = new DatabaseSettingsValidator().Validate(
            null,
            new DatabaseSettings { ConnectionString = "Host=localhost;Database=fiscal;Username=u;Password=p" });

        result.Succeeded.Should().BeTrue();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [Property("Requisito", "001/FR-012")]
    public void Banco_sem_string_de_conexao_falha_nomeando_a_chave(string? connectionString)
    {
        var result = new DatabaseSettingsValidator().Validate(
            null,
            new DatabaseSettings { ConnectionString = connectionString });

        result.Failed.Should().BeTrue();
        result.Failures.Should().ContainSingle()
            .Which.Should().Be($"Configuração inválida: {DatabaseKey}: ausente");
    }

    [TestCase("isto não é uma conexão")]
    [TestCase("Password=senha-super-secreta;Host=")]
    [Property("Requisito", "001/FR-012")]
    [Property("Requisito", "001/FR-013")]
    public void Banco_com_string_de_conexao_invalida_falha_sem_mostrar_o_valor(string connectionString)
    {
        var result = new DatabaseSettingsValidator().Validate(
            null,
            new DatabaseSettings { ConnectionString = connectionString });

        result.Failed.Should().BeTrue();
        var message = string.Join(' ', result.Failures!);
        message.Should().Contain(DatabaseKey);
        message.Should().NotContain("senha-super-secreta");
        message.Should().NotContain(connectionString);
    }

    [Test]
    [Property("Requisito", "001/FR-012")]
    public void Token_completo_passa_em_producao()
    {
        BearerValidator(Environments.Production).Validate(null, ValidBearer()).Succeeded.Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "001/FR-012")]
    public void Token_sem_emissor_falha_nomeando_a_chave()
    {
        var settings = ValidBearer();
        settings.ValidIssuer = " ";

        var result = BearerValidator(Environments.Development).Validate(null, settings);

        result.Failures.Should().ContainSingle()
            .Which.Should().Be($"Configuração inválida: {IssuerKey}: ausente");
    }

    [TestCaseSource(nameof(InvalidAudiences))]
    [Property("Requisito", "001/FR-012")]
    public void Token_sem_audiencia_ou_com_audiencia_vazia_falha(string[] audiences)
    {
        var settings = ValidBearer();
        settings.ValidAudiences = audiences;

        var result = BearerValidator(Environments.Development).Validate(null, settings);

        result.Failures.Should().ContainSingle()
            .Which.Should().Be($"Configuração inválida: {AudiencesKey}: pelo menos uma audiência, nenhuma vazia");
    }

    [Test]
    [Property("Requisito", "001/FR-012")]
    public void Authority_e_obrigatoria_fora_do_desenvolvimento()
    {
        var settings = ValidBearer();
        settings.Authority = null;

        var production = BearerValidator(Environments.Production).Validate(null, settings);
        var development = BearerValidator(Environments.Development).Validate(null, settings);

        production.Failures.Should().ContainSingle()
            .Which.Should().Be($"Configuração inválida: {AuthorityKey}: obrigatória fora do ambiente de desenvolvimento");
        development.Succeeded.Should().BeTrue();
    }

    [TestCase("identidade.exemplo")]
    [TestCase("http://identidade.exemplo")]
    [TestCase("/relativa")]
    [Property("Requisito", "001/FR-012")]
    public void Authority_precisa_ser_url_https_absoluta_fora_do_desenvolvimento(string authority)
    {
        var settings = ValidBearer();
        settings.Authority = authority;

        var result = BearerValidator(Environments.Production).Validate(null, settings);

        result.Failures.Should().ContainSingle()
            .Which.Should().Be($"Configuração inválida: {AuthorityKey}: deve ser uma URL https absoluta");
    }

    [Test]
    [Property("Requisito", "001/FR-012")]
    public void Varios_itens_invalidos_aparecem_todos_na_mesma_falha()
    {
        var settings = new BearerSettings { ValidIssuer = null, ValidAudiences = [], Authority = null };

        var result = BearerValidator(Environments.Production).Validate(null, settings);

        result.Failures.Should().HaveCount(3);
    }

    private static readonly string[] EmptyAudience = [""];
    private static readonly string[] BlankAmongValid = ["fiscal-documents", " "];

    private static IEnumerable<TestCaseData> InvalidAudiences()
    {
        yield return new TestCaseData((object)Array.Empty<string>()).SetName("nenhuma audiência");
        yield return new TestCaseData((object)EmptyAudience).SetName("audiência vazia");
        yield return new TestCaseData((object)BlankAmongValid).SetName("uma audiência em branco");
    }
}
