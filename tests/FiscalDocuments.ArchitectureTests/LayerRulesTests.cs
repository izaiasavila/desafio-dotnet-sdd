namespace FiscalDocuments.ArchitectureTests;

public sealed class LayerRulesTests
{
    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Domain_nao_referencia_outro_projeto_nem_pacote_externo()
    {
        var domain = ArchitectureRules.Load(ArchitectureRules.Domain);

        ArchitectureRules.NonBaseReferences(domain).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Application_so_referencia_o_Domain_entre_os_projetos()
    {
        var application = ArchitectureRules.Load(ArchitectureRules.Application);

        ArchitectureRules.ProjectReferencesOutside(application, ArchitectureRules.Domain).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Application_nao_usa_aspnetcore_efcore_npgsql_nem_rabbitmq()
    {
        var application = ArchitectureRules.Load(ArchitectureRules.Application);

        ArchitectureRules.TypesWithForbiddenDependencies(application).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Infrastructure_so_referencia_Application_e_Domain_entre_os_projetos()
    {
        var infrastructure = ArchitectureRules.Load(ArchitectureRules.Infrastructure);

        ArchitectureRules.ProjectReferencesOutside(
            infrastructure,
            ArchitectureRules.Application,
            ArchitectureRules.Domain).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Api_nao_referencia_o_Worker()
    {
        var api = ArchitectureRules.Load(ArchitectureRules.Api);

        ArchitectureRules.ProjectReferencesOutside(
            api,
            ArchitectureRules.Application,
            ArchitectureRules.Infrastructure,
            ArchitectureRules.Domain).Should().NotContain(ArchitectureRules.Worker);
    }

    // As mesmas regras, lidas dos .csproj: é onde a referência entre projetos está declarada, e o
    // compilador não grava no assembly uma referência que o código não usa.

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Domain_nao_declara_projeto_nem_pacote()
    {
        ArchitectureRules.DeclaredProjectReferencesOutside(ArchitectureRules.Domain).Should().BeEmpty();
        ArchitectureRules.DeclaredPackages(ArchitectureRules.Domain).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Os_projetos_declaram_so_as_referencias_da_tabela_de_camadas()
    {
        ArchitectureRules.DeclaredProjectReferencesOutside(ArchitectureRules.Application, ArchitectureRules.Domain)
            .Should().BeEmpty();
        ArchitectureRules.DeclaredProjectReferencesOutside(
            ArchitectureRules.Infrastructure, ArchitectureRules.Application, ArchitectureRules.Domain).Should().BeEmpty();
        ArchitectureRules.DeclaredProjectReferencesOutside(
            ArchitectureRules.Api, ArchitectureRules.Application, ArchitectureRules.Infrastructure).Should().BeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Application_nao_declara_pacote_de_aspnetcore_efcore_npgsql_nem_rabbitmq()
    {
        ArchitectureRules.DeclaredForbiddenPackages(ArchitectureRules.Application).Should().BeEmpty();
    }

    // Controles negativos: cada regra aplicada a um projeto que a viola de propósito tem de falhar.
    // Sem eles, uma regra que nunca falha passaria despercebida, principalmente com o Domain vazio.

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Controle_negativo_a_regra_de_dependencias_proibidas_pega_a_Infrastructure()
    {
        var infrastructure = ArchitectureRules.Load(ArchitectureRules.Infrastructure);

        ArchitectureRules.TypesWithForbiddenDependencies(infrastructure).Should().NotBeEmpty();
        ArchitectureRules.DeclaredForbiddenPackages(ArchitectureRules.Infrastructure).Should().NotBeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Controle_negativo_a_regra_do_Domain_pega_a_Application_que_usa_pacote_externo()
    {
        var application = ArchitectureRules.Load(ArchitectureRules.Application);

        ArchitectureRules.NonBaseReferences(application).Should().NotBeEmpty();
        ArchitectureRules.DeclaredPackages(ArchitectureRules.Application).Should().NotBeEmpty();
    }

    [Test]
    [Property("Requisito", "001/FR-018")]
    public void Controle_negativo_a_regra_de_referencias_pega_a_Api_e_a_Application()
    {
        var api = ArchitectureRules.Load(ArchitectureRules.Api);

        ArchitectureRules.ProjectReferencesOutside(api, ArchitectureRules.Application).Should()
            .Contain(ArchitectureRules.Infrastructure);
        ArchitectureRules.DeclaredProjectReferencesOutside(ArchitectureRules.Api, ArchitectureRules.Application)
            .Should().Contain(ArchitectureRules.Infrastructure);
        ArchitectureRules.DeclaredProjectReferencesOutside(ArchitectureRules.Application).Should()
            .Contain(ArchitectureRules.Domain);
    }
}
