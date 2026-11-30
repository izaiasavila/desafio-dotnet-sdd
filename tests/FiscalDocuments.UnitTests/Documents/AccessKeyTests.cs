using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class AccessKeyTests
{
    private static string Mask(string key, int firstPosition, int lastPosition)
    {
        var chars = key.ToCharArray();
        for (var i = firstPosition - 1; i < lastPosition; i++)
        {
            chars[i] = '*';
        }

        return new string(chars);
    }

    [Test]
    [Property("Requisito", "002/FR-022")]
    public void Chave_de_nfe_com_cnpj_fica_em_claro()
    {
        var key = new NfeSample().Key;

        AccessKey.TryCreate(DocumentType.Nfe, key, issuerIsCpf: false, out var accessKey).Should().BeTrue();

        accessKey.Value.Should().Be(key);
        accessKey.ContainsCpf.Should().BeFalse();
        accessKey.Display.Should().Be(key);
    }

    [Test]
    [Property("Requisito", "002/FR-022")]
    public void Chave_de_nfe_com_emitente_cpf_mascara_as_posicoes_7_a_20()
    {
        var key = new NfeSample { Issuer = SampleData.IssuerCpf }.Key;

        AccessKey.TryCreate(DocumentType.Nfe, key, issuerIsCpf: true, out var accessKey);

        accessKey.ContainsCpf.Should().BeTrue();
        accessKey.Display.Should().Be(Mask(key, 7, 20));
        accessKey.Display[..6].Should().Be(key[..6]);
        accessKey.Display[20..].Should().Be(key[20..]);
        accessKey.Display.Should().NotContain(SampleData.IssuerCpf);
    }

    [Test]
    [Property("Requisito", "002/FR-022")]
    public void Chave_com_000_nas_posicoes_7_a_9_e_mascarada_mesmo_sem_emitente_cpf()
    {
        var key = new NfeSample { Issuer = SampleData.IssuerCpf }.Key;

        AccessKey.TryCreate(DocumentType.Nfe, key, issuerIsCpf: false, out var accessKey);

        accessKey.ContainsCpf.Should().BeTrue();
        accessKey.Display.Should().Be(Mask(key, 7, 20));
    }

    [Test]
    [Property("Requisito", "002/FR-022")]
    public void Chave_de_cte_segue_a_mesma_regra_da_nfe()
    {
        var key = new CteSample { Issuer = SampleData.IssuerCpf }.Key;

        AccessKey.TryCreate(DocumentType.Cte, key, issuerIsCpf: true, out var accessKey);

        accessKey.Display.Should().Be(Mask(key, 7, 20));
    }

    [Test]
    [Property("Requisito", "002/FR-022")]
    public void Chave_de_nfse_com_inscricao_cpf_mascara_as_posicoes_10_a_23()
    {
        var key = new NfseSample { Issuer = SampleData.IssuerCpf }.Key;

        AccessKey.TryCreate(DocumentType.Nfse, key, issuerIsCpf: true, out var accessKey);

        key[8].Should().Be('1');
        accessKey.ContainsCpf.Should().BeTrue();
        accessKey.Display.Should().Be(Mask(key, 10, 23));
    }

    [Test]
    [Property("Requisito", "002/FR-022")]
    public void Chave_de_nfse_com_cnpj_fica_em_claro()
    {
        var key = new NfseSample().Key;

        AccessKey.TryCreate(DocumentType.Nfse, key, issuerIsCpf: false, out var accessKey);

        key[8].Should().Be('2');
        accessKey.ContainsCpf.Should().BeFalse();
        accessKey.Display.Should().Be(key);
    }

    [Test]
    [Property("Requisito", "002/FR-011")]
    public void Recusa_chave_com_tamanho_ou_formato_errado()
    {
        var nfe = new NfeSample().Key;
        var nfse = new NfseSample().Key;

        AccessKey.TryCreate(DocumentType.Nfe, nfe[..43], false, out _).Should().BeFalse();
        AccessKey.TryCreate(DocumentType.Nfe, nfe + "0", false, out _).Should().BeFalse();
        AccessKey.TryCreate(DocumentType.Nfe, nfse, false, out _).Should().BeFalse();
        AccessKey.TryCreate(DocumentType.Nfse, nfe, false, out _).Should().BeFalse();
        AccessKey.TryCreate(DocumentType.Nfe, "A" + nfe[1..], false, out _).Should().BeFalse();
        AccessKey.TryCreate(DocumentType.Nfe, nfe.ToLowerInvariant().Replace('0', 'a'), false, out _).Should().BeFalse();
        AccessKey.TryCreate(DocumentType.Nfe, string.Empty, false, out _).Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "002/FR-016")]
    public void Nao_confere_o_digito_verificador_da_chave()
    {
        var key = new NfeSample().Key;
        var wrongDigit = key[..43] + (key[43] == '0' ? '1' : '0');

        AccessKey.TryCreate(DocumentType.Nfe, wrongDigit, false, out _).Should().BeTrue();
    }
}
