using System.Security.Cryptography;
using System.Text;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Infrastructure.Security;
using FiscalDocuments.Tests.Shared;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class XmlProtectorTests
{
    private static EncryptionSettings Settings(params string[] keyIds)
    {
        var settings = new EncryptionSettings
        {
            ActiveKeyId = keyIds[0],
            IndexKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        };

        foreach (var id in keyIds)
        {
            settings.Keys[id] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        }

        return settings;
    }

    private static byte[] SampleBytes() => Encoding.UTF8.GetBytes(new NfseSample().Build() + "<!-- ação -->");

    [Test]
    [Property("Requisito", "002/FR-019")]
    [Property("Requisito", "002/SC-005")]
    public void Decifrado_volta_identico_ao_arquivo_byte_a_byte()
    {
        var protector = new AesGcmXmlProtector(Options.Create(Settings("k1")));
        var id = Guid.CreateVersion7();
        var plain = SampleBytes();

        var content = protector.Protect(id, plain);

        content.Ciphertext.Should().NotEqual(plain);
        protector.Unprotect(id, content).Should().Equal(plain);
    }

    [Test]
    [Property("Requisito", "002/FR-019")]
    public void Cada_gravacao_usa_um_nonce_novo_de_12_bytes_e_a_tag_tem_16()
    {
        var protector = new AesGcmXmlProtector(Options.Create(Settings("k1")));
        var id = Guid.CreateVersion7();
        var plain = SampleBytes();

        var first = protector.Protect(id, plain);
        var second = protector.Protect(id, plain);

        first.Nonce.Should().HaveCount(12);
        first.Tag.Should().HaveCount(16);
        first.Nonce.Should().NotEqual(second.Nonce);
        first.Ciphertext.Should().NotEqual(second.Ciphertext);
    }

    [Test]
    [Property("Requisito", "002/FR-019")]
    public void Conteudo_copiado_para_outro_documento_nao_decifra()
    {
        var protector = new AesGcmXmlProtector(Options.Create(Settings("k1")));
        var content = protector.Protect(Guid.CreateVersion7(), SampleBytes());

        var other = () => protector.Unprotect(Guid.CreateVersion7(), content);

        other.Should().Throw<CryptographicException>();
    }

    [Test]
    [Property("Requisito", "002/FR-019")]
    public void Conteudo_adulterado_nao_decifra()
    {
        var protector = new AesGcmXmlProtector(Options.Create(Settings("k1")));
        var id = Guid.CreateVersion7();
        var content = protector.Protect(id, SampleBytes());
        var tampered = content with { Ciphertext = [.. content.Ciphertext.Select((b, i) => i == 0 ? (byte)(b ^ 1) : b)] };

        var decrypt = () => protector.Unprotect(id, tampered);

        decrypt.Should().Throw<CryptographicException>();
    }

    [Test]
    [Property("Requisito", "002/FR-019")]
    public void Guarda_a_chave_que_cifrou_e_a_chave_antiga_continua_decifrando_depois_da_troca()
    {
        var oldSettings = Settings("k1");
        var id = Guid.CreateVersion7();
        var oldContent = new AesGcmXmlProtector(Options.Create(oldSettings)).Protect(id, SampleBytes());

        var rotated = new EncryptionSettings
        {
            ActiveKeyId = "k2",
            IndexKey = oldSettings.IndexKey,
        };
        rotated.Keys["k1"] = oldSettings.Keys["k1"];
        rotated.Keys["k2"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var protector = new AesGcmXmlProtector(Options.Create(rotated));
        var newContent = protector.Protect(id, SampleBytes());

        oldContent.KeyId.Should().Be("k1");
        newContent.KeyId.Should().Be("k2");
        protector.Unprotect(id, oldContent).Should().Equal(SampleBytes());
        protector.Unprotect(id, newContent).Should().Equal(SampleBytes());
    }

    [Test]
    [Property("Requisito", "002/FR-019")]
    public void Chave_que_saiu_da_configuracao_nao_decifra()
    {
        var protector = new AesGcmXmlProtector(Options.Create(Settings("k2")));
        var content = new ProtectedContent("k1", new byte[12], new byte[10], new byte[16]);

        var decrypt = () => protector.Unprotect(Guid.CreateVersion7(), content);

        decrypt.Should().Throw<InvalidOperationException>();
    }
}
