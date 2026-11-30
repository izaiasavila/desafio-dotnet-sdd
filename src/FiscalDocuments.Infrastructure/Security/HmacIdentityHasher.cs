using System.Security.Cryptography;
using System.Text;
using FiscalDocuments.Application.Documents.Ports;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Infrastructure.Security;

/// <summary>
/// HMAC-SHA256 com a chave de busca, sobre o valor normalizado precedido de um rótulo de contexto, para
/// um CPF e uma chave de acesso com o mesmo texto não colidirem (ADR 8).
/// </summary>
public sealed class HmacIdentityHasher : IIdentityHasher
{
    private const string AccessKeyLabel = "chave:";
    private const string PartyLabel = "cpfcnpj:";

    private readonly byte[] _indexKey;

    public HmacIdentityHasher(IOptions<EncryptionSettings> options)
    {
        _indexKey = Convert.FromBase64String(options.Value.IndexKey ?? throw new InvalidOperationException("Chave de busca não configurada."));
    }

    public byte[] HashAccessKey(string normalizedKey) => Hash(AccessKeyLabel, normalizedKey);

    public byte[] HashParty(string normalizedDocument) => Hash(PartyLabel, normalizedDocument);

    private byte[] Hash(string label, string value) => HMACSHA256.HashData(_indexKey, Encoding.UTF8.GetBytes(label + value));
}
