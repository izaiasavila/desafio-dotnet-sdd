namespace FiscalDocuments.Application.Documents.Ports;

public enum ReviewOutcome
{
    Applied,
    Stale,
}

public enum DeleteOutcome
{
    Deleted,
    AlreadyDeleted,
    NotFound,
    Stale,
}

public interface IDocumentCommands
{
    /// <summary>Grava o status revisado carregando a versão lida. Se a linha mudou desde a leitura, devolve <see cref="ReviewOutcome.Stale"/>.</summary>
    Task<(ReviewOutcome Outcome, DocumentDetail? Detail)> ReviewAsync(Guid id, string version, CancellationToken cancellationToken);

    /// <summary>Grava só a data da exclusão, sem tocar no status. Com <paramref name="version"/>, a versão precisa ser a atual.</summary>
    Task<DeleteOutcome> DeleteAsync(Guid id, string? version, CancellationToken cancellationToken);
}
