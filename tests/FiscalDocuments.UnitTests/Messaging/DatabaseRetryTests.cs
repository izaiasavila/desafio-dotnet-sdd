using FiscalDocuments.Infrastructure;
using FiscalDocuments.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FiscalDocuments.UnitTests.Messaging;

public sealed class DatabaseRetryTests
{
    [Test]
    [Property("Requisito", "004/FR-020")]
    public void O_acesso_ao_banco_nao_repete_por_conta_propria()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:FiscalDocuments"] = "Host=localhost;Database=x;Username=u;Password=p" })
            .Build();
        using var provider = new ServiceCollection().AddPersistence(configuration).BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<FiscalDocumentsDbContext>();

        context.Database.CreateExecutionStrategy().RetriesOnFailure.Should().BeFalse();
    }
}
