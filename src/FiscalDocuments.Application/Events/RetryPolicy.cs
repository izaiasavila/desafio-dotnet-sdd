namespace FiscalDocuments.Application.Events;

public enum RetryDestination
{
    Wait,
    Error,
}

/// <param name="Attempt">O número desta falha, que vai no contador da cópia.</param>
/// <param name="DelayMilliseconds">O tempo da espera, quando o destino é uma espera.</param>
public sealed record RetryDecision(RetryDestination Destination, int Attempt, int? DelayMilliseconds);

/// <summary>
/// Para onde vai um evento válido que falhou (ADR 12): com <c>k</c> igual às falhas anteriores mais um, a espera
/// <c>k</c> enquanto houver espera, e a fila de erro depois. O evento é tentado uma vez e mais uma por espera.
/// </summary>
public sealed class RetryPolicy
{
    private readonly int[] _delays;

    public RetryPolicy(IReadOnlyList<int> delaysMilliseconds)
    {
        if (delaysMilliseconds.Count == 0)
        {
            throw new ArgumentException("A política precisa de pelo menos uma espera.", nameof(delaysMilliseconds));
        }

        _delays = [.. delaysMilliseconds];
    }

    public IReadOnlyList<int> Delays => _delays;

    public int MaxAttempts => _delays.Length + 1;

    public static string WaitQueueName(string prefix, int delayMilliseconds) => $"{prefix}.summary.wait.{delayMilliseconds}";

    public RetryDecision Decide(int previousFailures)
    {
        var attempt = Math.Max(previousFailures, 0) + 1;

        return attempt <= _delays.Length
            ? new RetryDecision(RetryDestination.Wait, attempt, _delays[attempt - 1])
            : new RetryDecision(RetryDestination.Error, attempt, null);
    }
}
