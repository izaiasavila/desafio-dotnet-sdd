namespace FiscalDocuments.Domain.Documents;

/// <summary>
/// Chave de acesso sem o prefixo (<c>NFe</c>, <c>CTe</c> ou <c>NFS</c>). Diz se contém CPF e devolve a
/// forma de exibição, com <c>*</c> nas posições do documento do emitente. Não confere o dígito (ADR 19).
/// </summary>
public readonly record struct AccessKey
{
    private readonly string? _value;

    private AccessKey(DocumentType type, string value, bool containsCpf)
    {
        Type = type;
        _value = value;
        ContainsCpf = containsCpf;
    }

    public DocumentType Type { get; }

    public string Value => _value ?? string.Empty;

    public bool ContainsCpf { get; }

    public string Display => ContainsCpf ? Masked() : Value;

    /// <summary>Confere só o formato de 44 ou 50 posições, sem o prefixo, para quem filtra por chave.</summary>
    public static bool IsValidFormat(string? raw) =>
        raw is not null && (DocumentPatterns.NfeOrCteKey().IsMatch(raw) || DocumentPatterns.NfseKey().IsMatch(raw));

    public static bool TryCreate(DocumentType type, string? raw, bool issuerIsCpf, out AccessKey key)
    {
        key = default;

        if (raw is null)
        {
            return false;
        }

        var valid = type == DocumentType.Nfse
            ? DocumentPatterns.NfseKey().IsMatch(raw)
            : DocumentPatterns.NfeOrCteKey().IsMatch(raw);

        if (!valid)
        {
            return false;
        }

        var containsCpf = type == DocumentType.Nfse
            ? raw[8] == '1'
            : issuerIsCpf || raw.AsSpan(6, 3) is "000";

        key = new AccessKey(type, raw, containsCpf);

        return true;
    }

    private string Masked()
    {
        var (first, length) = Type == DocumentType.Nfse ? (9, 14) : (6, 14);

        return string.Concat(Value.AsSpan(0, first), new string('*', length), Value.AsSpan(first + length));
    }
}
