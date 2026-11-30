using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class FiscalDocumentsDbContext(DbContextOptions<FiscalDocumentsDbContext> options)
    : DbContext(options);
