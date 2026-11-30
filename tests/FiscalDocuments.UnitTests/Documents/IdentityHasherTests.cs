using System.Security.Cryptography;
using FiscalDocuments.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class IdentityHasherTests
{
    private static HmacIdentityHasher Hasher(byte[]? key = null) => new(Options.Create(new EncryptionSettings
    {
        ActiveKeyId = "k1",
        IndexKey = Convert.ToBase64String(key ?? new byte[32]),
    }));

    [Test]
    [Property("Requisito", "002/FR-021")]
    [Property("Requisito", "002/FR-023")]
    public void O_mesmo_valor_gera_sempre_o_mesmo_hash_de_32_bytes()
    {
        var hasher = Hasher();

        var first = hasher.HashParty("11222333000181");
        var second = hasher.HashParty("11222333000181");

        first.Should().HaveCount(32).And.Equal(second);
    }

    [Test]
    [Property("Requisito", "002/FR-021")]
    public void A_chave_de_acesso_e_o_documento_com_o_mesmo_texto_geram_hashes_diferentes()
    {
        var hasher = Hasher();

        hasher.HashAccessKey("12345678901").Should().NotEqual(hasher.HashParty("12345678901"));
    }

    [Test]
    [Property("Requisito", "002/FR-021")]
    public void Valores_diferentes_geram_hashes_diferentes()
    {
        var hasher = Hasher();

        hasher.HashParty("11222333000181").Should().NotEqual(hasher.HashParty("12345678000195"));
    }

    [Test]
    [Property("Requisito", "002/FR-021")]
    public void Outra_chave_de_busca_gera_outro_hash()
    {
        var other = RandomNumberGenerator.GetBytes(32);

        Hasher().HashParty("11222333000181").Should().NotEqual(Hasher(other).HashParty("11222333000181"));
    }
}
