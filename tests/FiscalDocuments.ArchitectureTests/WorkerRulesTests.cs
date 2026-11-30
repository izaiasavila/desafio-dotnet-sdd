namespace FiscalDocuments.ArchitectureTests;

public sealed class WorkerRulesTests
{
    [Test]
    [Property("Requisito", "004/FR-028")]
    public void O_worker_declara_so_application_e_infrastructure()
    {
        ArchitectureRules.DeclaredProjectReferencesOutside(
            ArchitectureRules.Worker, ArchitectureRules.Application, ArchitectureRules.Infrastructure).Should().BeEmpty();
        ArchitectureRules.DeclaredProjectReferencesOutside(ArchitectureRules.Worker).Should()
            .BeEquivalentTo([ArchitectureRules.Application, ArchitectureRules.Infrastructure]);
    }

    [Test]
    [Property("Requisito", "004/FR-028")]
    public void A_api_e_o_worker_nao_se_referenciam()
    {
        ArchitectureRules.DeclaredProjectReferencesOutside(ArchitectureRules.Api).Should().NotContain(ArchitectureRules.Worker);
        ArchitectureRules.DeclaredProjectReferencesOutside(ArchitectureRules.Worker).Should().NotContain(ArchitectureRules.Api);
        ArchitectureRules.Load(ArchitectureRules.Worker).GetReferencedAssemblies().Select(a => a.Name).Should().NotContain(ArchitectureRules.Api);
        ArchitectureRules.Load(ArchitectureRules.Api).GetReferencedAssemblies().Select(a => a.Name).Should().NotContain(ArchitectureRules.Worker);
    }

    [Test]
    [Property("Requisito", "004/FR-028")]
    public void A_application_e_a_api_nao_usam_o_rabbitmq()
    {
        ArchitectureRules.Load(ArchitectureRules.Application).GetReferencedAssemblies().Select(a => a.Name).Should().NotContain("RabbitMQ.Client");
        ArchitectureRules.Load(ArchitectureRules.Api).GetReferencedAssemblies().Select(a => a.Name).Should().NotContain("RabbitMQ.Client");
        ArchitectureRules.DeclaredPackages(ArchitectureRules.Api).Should().NotContain(package => package.StartsWith("RabbitMQ", StringComparison.Ordinal));
        ArchitectureRules.DeclaredPackages(ArchitectureRules.Application).Should().NotContain(package => package.StartsWith("RabbitMQ", StringComparison.Ordinal));
    }

    [Test]
    [Property("Requisito", "004/FR-028")]
    public void Controle_negativo_a_infrastructure_usa_o_rabbitmq()
    {
        ArchitectureRules.DeclaredPackages(ArchitectureRules.Infrastructure).Should().Contain("RabbitMQ.Client");
    }
}
