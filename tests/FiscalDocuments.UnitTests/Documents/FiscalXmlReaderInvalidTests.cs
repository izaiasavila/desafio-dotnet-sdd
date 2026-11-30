using System.Text;
using FiscalDocuments.Infrastructure.Xml;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.UnitTests.Documents;

/// <summary>Catálogo de XMLs que a leitura recusa, um por situação, com o <c>code</c> esperado.</summary>
public sealed class FiscalXmlReaderInvalidTests
{
    private static string Nfe() => new NfeSample().Build();

    private static string Change(string oldText, string newText) => XmlMutations.Replace(Nfe(), oldText, newText);

    private static IEnumerable<TestCaseData> Catalog()
    {
        yield return Case("mal formado", () => "<nfeProc><NFe>", "xml.malformado");
        yield return Case("vazio", () => string.Empty, "xml.malformado");
        yield return Case("DTD", () => "<!DOCTYPE nfeProc [<!ENTITY a \"b\">]>" + Nfe(), "xml.dtd_proibido");
        yield return Case("entidade externa", () => "<!DOCTYPE nfeProc [<!ENTITY x SYSTEM \"file:///etc/hosts\">]>" + Nfe(), "xml.dtd_proibido");
        yield return Case("raiz desconhecida", () => "<foo xmlns=\"http://www.portalfiscal.inf.br/nfe\"/>", "xml.raiz_desconhecida");
        yield return Case("namespace desconhecido", () => new NfeSample { Namespace = "http://outro" }.Build(), "xml.raiz_desconhecida");
        yield return Case("evento fiscal", () => new NfeSample { Root = "procEventoNFe" }.Build(), "xml.raiz_desconhecida");
        yield return Case("CT-e OS", () => new CteSample { Root = "cteOSProc" }.Build(), "xml.raiz_desconhecida");
        yield return Case("modelo 65", () => new NfeSample { Model = "65" }.Build(), "xml.modelo_nao_aceito");
        yield return Case("campo ausente", () => Change("<nNF>123</nNF>", string.Empty), "xml.campo_ausente");
        yield return Case("emitente ausente", () => Change("<CNPJ>" + SampleData.IssuerCnpj + "</CNPJ>", string.Empty), "xml.campo_ausente");
        yield return Case("série com zero à esquerda", () => Change("<serie>1</serie>", "<serie>01</serie>"), "xml.campo_invalido");
        yield return Case("número com zero à esquerda", () => Change("<nNF>123</nNF>", "<nNF>0123</nNF>"), "xml.campo_invalido");
        yield return Case("data sem fuso", () => Change("2026-05-10T14:30:00-03:00", "2026-05-10T14:30:00"), "xml.campo_invalido");
        yield return Case("data com Z", () => Change("2026-05-10T14:30:00-03:00", "2026-05-10T14:30:00Z"), "xml.campo_invalido");
        yield return Case("data com fração", () => Change("2026-05-10T14:30:00-03:00", "2026-05-10T14:30:00.5-03:00"), "xml.campo_invalido");
        yield return Case("valor com três casas", () => Change("1500.00", "1500.001"), "xml.campo_invalido");
        yield return Case("valor com zero à esquerda", () => Change("1500.00", "01500.00"), "xml.campo_invalido");
        yield return Case("valor acima do limite", () => Change("1500.00", "12345678901234.00"), "xml.campo_invalido");
        yield return Case("UF desconhecida", () => Change("<UF>PE</UF>", "<UF>XX</UF>"), "xml.campo_invalido");
        yield return Case("UF EX no emitente", () => Change("<UF>PE</UF>", "<UF>EX</UF>"), "xml.campo_invalido");
        yield return Case("CNPJ minúsculo", () => new NfeSample { Issuer = SampleData.AlphanumericCnpj.ToLowerInvariant() }.Build(), "xml.campo_invalido");
        yield return Case("CPF mal formado", () => new NfeSample { Issuer = "1234567890" }.Build().Replace("<CNPJ>1234567890</CNPJ>", "<CPF>1234567890</CPF>", StringComparison.Ordinal), "xml.campo_invalido");
        yield return Case("chave mal formada", () => Change("Id=\"NFe" + new NfeSample().Key + "\"", "Id=\"NFe123\""), "xml.campo_invalido");
    }

    private static TestCaseData Case(string name, Func<string> xml, string code) => new TestCaseData(xml, code).SetName(name);

    [TestCaseSource(nameof(Catalog))]
    [Property("Requisito", "002/FR-010")]
    [Property("Requisito", "002/FR-011")]
    [Property("Requisito", "002/FR-012")]
    [Property("Requisito", "002/FR-013")]
    [Property("Requisito", "002/SC-003")]
    public void Recusa_com_o_codigo_esperado_sem_citar_valor(Func<string> xml, string code)
    {
        var result = new FiscalXmlReader().Read(Encoding.UTF8.GetBytes(xml()));

        result.Document.Should().BeNull();
        result.Error!.Code.Should().Be(code);
        result.Error.Message.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    [Property("Requisito", "002/SC-003")]
    public void O_catalogo_cobre_pelo_menos_20_situacoes()
    {
        Catalog().Count().Should().BeGreaterThanOrEqualTo(20);
    }
}
