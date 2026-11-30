namespace FiscalDocuments.ArchitectureTests;

public sealed class LoadSeedRulesTests
{
    [Test]
    [Property("Requisito", "005/FR-004")]
    public void O_semeador_declara_so_application_e_infrastructure()
    {
        ArchitectureRules.DeclaredProjectReferencesOutside(
            ArchitectureRules.LoadSeed, ArchitectureRules.Application, ArchitectureRules.Infrastructure).Should().BeEmpty();
        ArchitectureRules.DeclaredProjectReferencesOutside(ArchitectureRules.LoadSeed).Should()
            .BeEquivalentTo([ArchitectureRules.Application, ArchitectureRules.Infrastructure]);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public void Nenhum_projeto_de_src_referencia_o_semeador()
    {
        foreach (var project in new[] { ArchitectureRules.Domain, ArchitectureRules.Application, ArchitectureRules.Infrastructure, ArchitectureRules.Api, ArchitectureRules.Worker })
        {
            ArchitectureRules.DeclaredProjectReferencesOutside(project).Should().NotContain(ArchitectureRules.LoadSeed, project);
        }
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public void O_semeador_nao_declara_pacote_do_rabbitmq()
    {
        ArchitectureRules.DeclaredPackages(ArchitectureRules.LoadSeed).Should().NotContain(package => package.StartsWith("RabbitMQ", StringComparison.Ordinal));
    }
}
