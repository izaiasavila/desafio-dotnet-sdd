namespace FiscalDocuments.Application.Results;

/// <summary>Um erro esperado de um caso de uso.</summary>
public sealed class Error
{
    public Error(
        ErrorType type,
        string code,
        string message,
        IReadOnlyDictionary<string, string[]>? fields = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(message);

        if (fields is not null && type != ErrorType.Validation)
        {
            throw new ArgumentException("Erros por campo só existem no tipo Validation.", nameof(fields));
        }

        Type = type;
        Code = code;
        Message = message;
        Fields = fields;
    }

    public ErrorType Type { get; }

    public string Code { get; }

    public string Message { get; }

    /// <summary>Mensagens por nome de campo. Só no erro de tipo <see cref="ErrorType.Validation"/>.</summary>
    public IReadOnlyDictionary<string, string[]>? Fields { get; }
}
