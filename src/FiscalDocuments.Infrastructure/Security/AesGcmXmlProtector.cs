using System.Security.Cryptography;
using FiscalDocuments.Application.Documents.Ports;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Infrastructure.Security;

/// <summary>
/// AES-256-GCM com nonce aleatório de 12 bytes por gravação e o identificador do documento como dado
/// associado. Cada conteúdo guarda a chave que o cifrou, então a chave ativa pode mudar sem recifrar (ADR 7).
/// </summary>
public sealed class AesGcmXmlProtector : IXmlProtector
{
    private const int NonceSize = 12;
    private const int TagSize = 16;

    private readonly Dictionary<string, byte[]> _keys;
    private readonly string _activeKeyId;

    public AesGcmXmlProtector(IOptions<EncryptionSettings> options)
    {
        var settings = options.Value;
        _keys = settings.Keys.ToDictionary(pair => pair.Key, pair => Convert.FromBase64String(pair.Value), StringComparer.Ordinal);
        _activeKeyId = settings.ActiveKeyId ?? throw new InvalidOperationException("Chave de cifra ativa não configurada.");
    }

    public ProtectedContent Protect(Guid documentId, byte[] plain)
    {
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[plain.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(KeyFor(_activeKeyId), TagSize);
        aes.Encrypt(nonce, plain, ciphertext, tag, documentId.ToByteArray());

        return new ProtectedContent(_activeKeyId, nonce, ciphertext, tag);
    }

    public byte[] Unprotect(Guid documentId, ProtectedContent content)
    {
        var plain = new byte[content.Ciphertext.Length];

        using var aes = new AesGcm(KeyFor(content.KeyId), TagSize);
        aes.Decrypt(content.Nonce, content.Ciphertext, content.Tag, plain, documentId.ToByteArray());

        return plain;
    }

    private byte[] KeyFor(string keyId) =>
        _keys.TryGetValue(keyId, out var key)
            ? key
            : throw new InvalidOperationException($"A chave de cifra '{keyId}' não está na configuração.");
}
