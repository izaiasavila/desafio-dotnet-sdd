namespace FiscalDocuments.Application.Documents.Ports;

/// <summary>Um evento pendente do outbox, como vai para o broker.</summary>
public sealed record PendingEvent(Guid Id, string Type, string Payload, DateTimeOffset CreatedAt);

/// <summary>
/// Um lote de pendentes travado para um só Worker. Os eventos marcados só valem como enviados depois do commit;
/// descartar o lote sem commit devolve todos à fila de pendentes.
/// </summary>
public interface IOutboxBatch : IAsyncDisposable
{
    IReadOnlyList<PendingEvent> Events { get; }

    Task MarkSentAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task CommitAsync(CancellationToken cancellationToken);
}

public interface IOutboxStore
{
    /// <summary>Trava e devolve até <paramref name="batchSize"/> pendentes que nenhum outro Worker travou.</summary>
    Task<IOutboxBatch> ClaimPendingAsync(int batchSize, CancellationToken cancellationToken);

    /// <summary>Apaga os enviados antes de <paramref name="cutoff"/> e devolve quantos apagou.</summary>
    Task<int> DeleteSentBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken);
}

public interface IEventPublisher
{
    /// <summary>Publica e só volta depois da confirmação do broker. Lança exceção se o broker recusar ou não tiver rota.</summary>
    Task PublishAsync(PendingEvent pending, CancellationToken cancellationToken);
}

/// <summary>O broker recusou, não confirmou ou não tinha rota para a publicação. O evento continua pendente.</summary>
public sealed class PublishFailedException : Exception
{
    public PublishFailedException()
    {
    }

    public PublishFailedException(string message)
        : base(message)
    {
    }

    public PublishFailedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
