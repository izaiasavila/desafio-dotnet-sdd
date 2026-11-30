namespace FiscalDocuments.Infrastructure.Security;

/// <summary>Chaves de cifra e de busca. Os valores são Base64 de 32 bytes e nunca ficam no repositório.</summary>
public sealed class EncryptionSettings
{
    public const string Section = "Encryption";

    /// <summary>Identificador da chave de cifra para o valor em Base64. Mantém as antigas enquanto houver conteúdo cifrado com elas.</summary>
    public Dictionary<string, string> Keys { get; } = new(StringComparer.Ordinal);

    public string? ActiveKeyId { get; set; }

    public string? IndexKey { get; set; }
}
