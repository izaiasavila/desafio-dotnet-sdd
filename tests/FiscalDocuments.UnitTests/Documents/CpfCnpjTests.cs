using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class CpfCnpjTests
{
    [Test]
    [Property("Requisito", "002/FR-023")]
    public void Retira_a_pontuacao_do_cnpj_e_do_cpf()
    {
        CpfCnpj.TryCreate("11.222.333/0001-81", out var cnpj).Should().BeTrue();
        CpfCnpj.TryCreate("123.456.789-09", out var cpf).Should().BeTrue();

        cnpj.Value.Should().Be("11222333000181");
        cpf.Value.Should().Be("12345678909");
    }

    [Test]
    [Property("Requisito", "002/FR-023")]
    public void O_mesmo_numero_com_e_sem_pontuacao_vira_o_mesmo_valor()
    {
        CpfCnpj.TryCreate("11.222.333/0001-81", out var punctuated);
        CpfCnpj.TryCreate("11222333000181", out var plain);

        punctuated.Value.Should().Be(plain.Value);
    }

    [Test]
    [Property("Requisito", "002/FR-013")]
    public void Aceita_o_cnpj_alfanumerico_em_maiusculas()
    {
        CpfCnpj.TryCreate(SampleData.AlphanumericCnpj, out var cnpj).Should().BeTrue();

        cnpj.IsCpf.Should().BeFalse();
        cnpj.Value.Should().Be(SampleData.AlphanumericCnpj);
    }

    [Test]
    [Property("Requisito", "002/FR-023")]
    public void Nao_troca_letras_minusculas_por_maiusculas()
    {
        CpfCnpj.TryCreate(SampleData.AlphanumericCnpj.ToLowerInvariant(), out _).Should().BeFalse();
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("123")]
    [TestCase("1234567890A")]
    [TestCase("1122233300018")]
    [TestCase("112223330001811")]
    [TestCase("112223330001X1")]
    [Property("Requisito", "002/FR-013")]
    public void Recusa_o_que_nao_e_cpf_nem_cnpj(string raw)
    {
        CpfCnpj.TryCreate(raw, out _).Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "002/FR-021")]
    public void O_cpf_aparece_mascarado_e_o_cnpj_em_claro()
    {
        CpfCnpj.TryCreate(SampleData.IssuerCpf, out var cpf);
        CpfCnpj.TryCreate(SampleData.IssuerCnpj, out var cnpj);

        cpf.IsCpf.Should().BeTrue();
        cpf.Display.Should().Be("***.456.789-**");
        cnpj.Display.Should().Be(SampleData.IssuerCnpj);
    }

    [Test]
    [Property("Requisito", "002/FR-021")]
    public void A_forma_mascarada_do_cpf_nao_contem_o_numero_inteiro()
    {
        CpfCnpj.TryCreate(SampleData.PersonCpf, out var cpf);

        cpf.Display.Should().NotContain(SampleData.PersonCpf);
        cpf.Display.Replace("*", string.Empty, StringComparison.Ordinal).Count(char.IsDigit).Should().Be(6);
    }
}
