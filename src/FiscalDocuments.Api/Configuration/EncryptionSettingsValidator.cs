using FiscalDocuments.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Api.Configuration;

/// <summary>Confere as chaves de cifra e de busca. A mensagem cita a chave e a regra, nunca o valor.</summary>
public sealed class EncryptionSettingsValidator : IValidateOptions<EncryptionSettings>
{
    private const string Prefix = "Configuração inválida: ";
    private const string KeysKey = "Encryption:Keys";
    private const string ActiveKey = "Encryption:ActiveKeyId";
    private const string IndexKey = "Encryption:IndexKey";
    private const string Base64Rule = "deve ser Base64 de 32 bytes";

    public ValidateOptionsResult Validate(string? name, EncryptionSettings options)
    {
        if (options.Keys.Count == 0)
        {
            return Fail(KeysKey, "ausente");
        }

        foreach (var (id, value) in options.Keys)
        {
            if (!Is32BytesBase64(value))
            {
                return Fail($"{KeysKey}:{id}", Base64Rule);
            }
        }

        if (string.IsNullOrWhiteSpace(options.ActiveKeyId))
        {
            return Fail(ActiveKey, "ausente");
        }

        if (!options.Keys.ContainsKey(options.ActiveKeyId))
        {
            return Fail(ActiveKey, $"deve existir em {KeysKey}");
        }

        if (string.IsNullOrWhiteSpace(options.IndexKey))
        {
            return Fail(IndexKey, "ausente");
        }

        return Is32BytesBase64(options.IndexKey) ? ValidateOptionsResult.Success : Fail(IndexKey, Base64Rule);
    }

    private static ValidateOptionsResult Fail(string key, string rule) => ValidateOptionsResult.Fail($"{Prefix}{key}: {rule}");

    private static bool Is32BytesBase64(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var buffer = new byte[value.Length];

        return Convert.TryFromBase64String(value, buffer, out var written) && written == 32;
    }
}
