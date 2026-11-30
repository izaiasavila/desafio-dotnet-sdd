using System.Security.Cryptography;
using FiscalDocuments.Api.Configuration;
using FiscalDocuments.Infrastructure.Security;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class EncryptionSettingsValidatorTests
{
    private static string Key(int bytes = 32) => Convert.ToBase64String(RandomNumberGenerator.GetBytes(bytes));

    private static EncryptionSettings Valid()
    {
        var settings = new EncryptionSettings { ActiveKeyId = "k1", IndexKey = Key() };
        settings.Keys["k1"] = Key();

        return settings;
    }

    private static string? FailureOf(EncryptionSettings settings)
    {
        var result = new EncryptionSettingsValidator().Validate(null, settings);

        return result.Failed ? result.FailureMessage : null;
    }

    [Test]
    [Property("Requisito", "002/FR-027")]
    public void Configuracao_completa_passa()
    {
        FailureOf(Valid()).Should().BeNull();
    }

    [Test]
    [Property("Requisito", "002/FR-027")]
    public void Lista_de_chaves_vazia_falha_nomeando_encryption_keys()
    {
        var settings = Valid();
        settings.Keys.Clear();

        FailureOf(settings).Should().Be("Configuração inválida: Encryption:Keys: ausente");
    }

    [Test]
    [Property("Requisito", "002/FR-027")]
    [Property("Requisito", "002/FR-028")]
    public void Chave_que_nao_e_base64_ou_tem_tamanho_errado_falha_sem_mostrar_o_valor()
    {
        const string secret = "segredo-que-nao-e-base64";
        var notBase64 = Valid();
        notBase64.Keys["k1"] = secret;
        var wrongSize = Valid();
        var sixteen = Key(16);
        wrongSize.Keys["k1"] = sixteen;

        FailureOf(notBase64).Should().Be("Configuração inválida: Encryption:Keys:k1: deve ser Base64 de 32 bytes").And.NotContain(secret);
        FailureOf(wrongSize).Should().Be("Configuração inválida: Encryption:Keys:k1: deve ser Base64 de 32 bytes").And.NotContain(sixteen);
    }

    [TestCase(null, "Configuração inválida: Encryption:ActiveKeyId: ausente")]
    [TestCase("", "Configuração inválida: Encryption:ActiveKeyId: ausente")]
    [TestCase("outra", "Configuração inválida: Encryption:ActiveKeyId: deve existir em Encryption:Keys")]
    [Property("Requisito", "002/FR-027")]
    public void Chave_ativa_ausente_ou_fora_da_lista_falha(string? active, string expected)
    {
        var settings = Valid();
        settings.ActiveKeyId = active;

        FailureOf(settings).Should().Be(expected);
    }

    [Test]
    [Property("Requisito", "002/FR-027")]
    [Property("Requisito", "002/FR-028")]
    public void Chave_de_busca_ausente_ou_de_tamanho_errado_falha_sem_mostrar_o_valor()
    {
        var missing = Valid();
        missing.IndexKey = null;
        var wrongSize = Valid();
        var sixteen = Key(16);
        wrongSize.IndexKey = sixteen;

        FailureOf(missing).Should().Be("Configuração inválida: Encryption:IndexKey: ausente");
        FailureOf(wrongSize).Should().Be("Configuração inválida: Encryption:IndexKey: deve ser Base64 de 32 bytes").And.NotContain(sixteen);
    }
}
