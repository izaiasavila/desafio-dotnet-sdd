using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FiscalDocuments.Infrastructure.Persistence;

/// <summary>
/// Usada só pelas ferramentas do EF (<c>dotnet ef migrations add</c>), para gerar migrations sem subir
/// a API nem precisar de banco. A conexão aqui nunca é aberta.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<FiscalDocumentsDbContext>
{
    public FiscalDocumentsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<FiscalDocumentsDbContext>()
            .UseNpgsql("Host=localhost;Database=design_time")
            .Options;

        return new FiscalDocumentsDbContext(options);
    }
}
