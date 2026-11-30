using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class UfMoneyTests
{
    private static readonly string[] AllStates =
    [
        "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
        "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO",
    ];

    [TestCaseSource(nameof(AllStates))]
    [Property("Requisito", "002/FR-011")]
    public void Aceita_as_27_ufs(string uf)
    {
        Uf.TryCreate(uf, allowForeign: false, out var value).Should().BeTrue();

        value.Value.Should().Be(uf);
    }

    [TestCase("XX")]
    [TestCase("pe")]
    [TestCase("P")]
    [TestCase("")]
    [TestCase("EX")]
    [Property("Requisito", "002/FR-011")]
    public void Recusa_uf_desconhecida_e_ex_para_o_emitente(string uf)
    {
        Uf.TryCreate(uf, allowForeign: false, out _).Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "002/FR-014")]
    public void Aceita_ex_no_participante()
    {
        Uf.TryCreate("EX", allowForeign: true, out var value).Should().BeTrue();

        value.Value.Should().Be("EX");
    }

    [TestCase("0", 0)]
    [TestCase("0.50", 0.50)]
    [TestCase("1", 1)]
    [TestCase("1500.00", 1500.00)]
    [TestCase("320.50", 320.50)]
    [TestCase("9999999999999.99", 9999999999999.99)]
    [Property("Requisito", "002/FR-011")]
    public void Aceita_valores_no_formato_do_leiaute(string text, double expected)
    {
        Money.TryCreate(text, maxIntegerDigits: 13, out var money).Should().BeTrue();

        money.Value.Should().Be((decimal)expected);
    }

    [TestCase("")]
    [TestCase("-1")]
    [TestCase("1,5")]
    [TestCase("0.5")]
    [TestCase("01.00")]
    [TestCase("1500.001")]
    [TestCase("1500.0")]
    [TestCase("abc")]
    [TestCase("99999999999999.00")]
    [Property("Requisito", "002/FR-011")]
    public void Recusa_valores_fora_do_formato_ou_acima_do_limite_da_nfe_e_do_cte(string text)
    {
        Money.TryCreate(text, maxIntegerDigits: 13, out _).Should().BeFalse();
    }

    [Test]
    [Property("Requisito", "002/FR-011")]
    public void A_nfse_aceita_ate_15_inteiros_e_recusa_16()
    {
        Money.TryCreate("999999999999999.99", maxIntegerDigits: 15, out _).Should().BeTrue();
        Money.TryCreate("9999999999999999.99", maxIntegerDigits: 15, out _).Should().BeFalse();
    }
}
