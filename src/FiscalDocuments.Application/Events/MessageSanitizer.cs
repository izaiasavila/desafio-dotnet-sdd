namespace FiscalDocuments.Application.Events;

/// <summary>
/// O que pode passar de uma mensagem recebida para uma cópia (espera, erro ou rejeitada). Tudo vem de fora, então só
/// passa o que não tem como carregar um dado pessoal: um identificador que é GUID, o tipo conhecido e o contador.
/// </summary>
public static class MessageSanitizer
{
    public const string AttemptHeader = "x-attempt";
    public const string KnownType = "DocumentReceived";
    public const string UnknownType = "unknown";

    /// <summary>O identificador original se for um GUID; senão um GUID novo. Um texto livre, mesmo só com dígitos, pode ser um CPF.</summary>
    public static string SafeMessageId(string? original) =>
        original is not null && Guid.TryParseExact(original, "D", out _) ? original : Guid.NewGuid().ToString();

    /// <summary>O tipo original só se for o do evento; senão <c>unknown</c>. Um tipo livre pode ser um nome.</summary>
    public static string SafeType(string? original) =>
        string.Equals(original, KnownType, StringComparison.Ordinal) ? KnownType : UnknownType;

    /// <summary>Os cabeçalhos que sobrevivem a uma cópia: só o contador de tentativas, e só se for um número.</summary>
    public static IReadOnlyDictionary<string, object> KnownHeaders(IDictionary<string, object?>? headers)
    {
        var known = new Dictionary<string, object>(StringComparer.Ordinal);

        if (headers is not null && headers.TryGetValue(AttemptHeader, out var value) && AsInt(value) is { } attempt)
        {
            known[AttemptHeader] = attempt;
        }

        return known;
    }

    /// <summary>Quantas vezes a mensagem já falhou, pelo contador. Ausente, negativo ou fora do formato vale zero.</summary>
    public static int AttemptsOf(IDictionary<string, object?>? headers) =>
        headers is not null && headers.TryGetValue(AttemptHeader, out var value) && AsInt(value) is { } attempts && attempts > 0
            ? attempts
            : 0;

    private static int? AsInt(object? value) => value switch
    {
        int number => number,
        long number when number is >= int.MinValue and <= int.MaxValue => (int)number,
        short number => number,
        byte number => number,
        sbyte number => number,
        ushort number => number,
        uint number when number <= int.MaxValue => (int)number,
        _ => null,
    };
}
