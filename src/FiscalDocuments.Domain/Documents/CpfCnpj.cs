namespace FiscalDocuments.Domain.Documents;

/// <summary>
/// CPF ou CNPJ normalizado. Retira só a pontuação (pontos, barra e traço) e não troca letras:
/// o CNPJ alfanumérico só vale em maiúsculas. Não confere o dígito verificador (ADR 19).
/// </summary>
public readonly record struct CpfCnpj
{
    private readonly string? _value;

    private CpfCnpj(string value)
    {
        _value = value;
    }

    public string Value => _value ?? string.Empty;

    public bool IsCpf => Value.Length == 11;

    /// <summary>CNPJ em claro, ou CPF na forma <c>***.456.789-**</c>, que mostra só os seis dígitos do meio.</summary>
    public string Display => IsCpf ? $"***.{Value[3..6]}.{Value[6..9]}-**" : Value;

    public static bool TryCreate(string? raw, out CpfCnpj result)
    {
        result = default;

        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var normalized = raw.Replace(".", string.Empty, StringComparison.Ordinal)
            .Replace("/", string.Empty, StringComparison.Ordinal)
            .Replace("-", string.Empty, StringComparison.Ordinal);

        if (!DocumentPatterns.Cpf().IsMatch(normalized) && !DocumentPatterns.Cnpj().IsMatch(normalized))
        {
            return false;
        }

        result = new CpfCnpj(normalized);

        return true;
    }
}
