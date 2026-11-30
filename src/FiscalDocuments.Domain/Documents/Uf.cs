namespace FiscalDocuments.Domain.Documents;

/// <summary>Uma das 27 UFs. <c>EX</c> só vale para participante estrangeiro, nunca para o emitente.</summary>
public readonly record struct Uf
{
    private static readonly HashSet<string> States = new(StringComparer.Ordinal)
    {
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
        "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO",
    };

    private readonly string? _value;

    private Uf(string value)
    {
        _value = value;
    }

    public string Value => _value ?? string.Empty;

    public static bool TryCreate(string? raw, bool allowForeign, out Uf uf)
    {
        uf = default;

        if (raw is null || !(States.Contains(raw) || (allowForeign && raw == "EX")))
        {
            return false;
        }

        uf = new Uf(raw);

        return true;
    }
}
