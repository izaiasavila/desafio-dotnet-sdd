using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class AccessKeyFormatTests
{
    [Test]
    [Property("Requisito", "003/FR-006")]
    public void Aceita_as_chaves_de_44_e_de_50_posicoes_sem_prefixo()
    {
        AccessKey.IsValidFormat(new NfeSample().Key).Should().BeTrue();
        AccessKey.IsValidFormat(new CteSample().Key).Should().BeTrue();
        AccessKey.IsValidFormat(new NfseSample().Key).Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "003/FR-006")]
    public void Recusa_tamanho_errado_prefixo_letras_minusculas_e_vazio()
    {
        var key = new NfeSample().Key;

        AccessKey.IsValidFormat(key[..43]).Should().BeFalse();
        AccessKey.IsValidFormat(key + "0").Should().BeFalse();
        AccessKey.IsValidFormat("NFe" + key).Should().BeFalse();
        AccessKey.IsValidFormat(key.Replace('0', 'a')).Should().BeFalse();
        AccessKey.IsValidFormat(string.Empty).Should().BeFalse();
        AccessKey.IsValidFormat(null).Should().BeFalse();
    }
}
