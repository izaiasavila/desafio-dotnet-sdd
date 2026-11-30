using System.Text.RegularExpressions;

namespace FiscalDocuments.Domain.Documents;

/// <summary>Formatos de docs/arquitetura.md, seção "Formatos comuns".</summary>
internal static partial class DocumentPatterns
{
    [GeneratedRegex("^[0-9]{11}$")]
    public static partial Regex Cpf();

    [GeneratedRegex("^[A-Z0-9]{12}[0-9]{2}$")]
    public static partial Regex Cnpj();

    [GeneratedRegex("^[0-9]{6}[A-Z0-9]{12}[0-9]{26}$")]
    public static partial Regex NfeOrCteKey();

    [GeneratedRegex("^[0-9]{9}[A-Z0-9]{14}[0-9]{27}$")]
    public static partial Regex NfseKey();
}
