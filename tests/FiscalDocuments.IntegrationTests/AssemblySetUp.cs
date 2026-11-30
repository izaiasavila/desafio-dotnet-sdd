using FiscalDocuments.IntegrationTests.Infrastructure;

namespace FiscalDocuments.IntegrationTests;

/// <summary>Sobe os servidores uma vez por execução da suíte de integração.</summary>
[SetUpFixture]
public sealed class AssemblySetUp
{
    [OneTimeSetUp]
    public static Task StartEnvironmentAsync() => TestEnvironment.StartAsync();

    [OneTimeTearDown]
    public static Task StopEnvironmentAsync() => TestEnvironment.StopAsync();
}
