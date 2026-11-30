using System.Globalization;
using System.Text;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Infrastructure.Xml;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.UnitTests.Documents;

public sealed class FiscalXmlReaderTests
{
    private readonly FiscalXmlReader _reader = new();

    private ParsedDocument ReadOk(string xml)
    {
        var result = _reader.Read(Encoding.UTF8.GetBytes(xml));

        result.Error.Should().BeNull();
        return result.Document!;
    }

    private XmlReadError ReadError(string xml)
    {
        var result = _reader.Read(Encoding.UTF8.GetBytes(xml));

        result.Document.Should().BeNull();
        return result.Error!;
    }

    [Test]
    [Property("Requisito", "002/FR-009")]
    public void Le_a_nfe_com_os_campos_do_leiaute()
    {
        var sample = new NfeSample();

        var document = ReadOk(sample.Build());

        document.Type.Should().Be(DocumentType.Nfe);
        document.AccessKey.Value.Should().Be(sample.Key);
        document.Number.Should().Be("123");
        document.Series.Should().Be("1");
        document.IssuedAt.Should().Be(DateTimeOffset.Parse("2026-05-10T14:30:00-03:00", CultureInfo.InvariantCulture));
        document.Issuer.Value.Should().Be(SampleData.IssuerCnpj);
        document.IssuerUf.Value.Should().Be("PE");
        document.Recipient!.Value.Value.Should().Be(SampleData.RecipientCnpj);
        document.TotalAmount.Value.Should().Be(1500.00m);
    }

    [Test]
    [Property("Requisito", "002/FR-009")]
    public void Le_o_cte_com_os_campos_do_leiaute()
    {
        var sample = new CteSample();

        var document = ReadOk(sample.Build());

        document.Type.Should().Be(DocumentType.Cte);
        document.AccessKey.Value.Should().Be(sample.Key);
        document.Number.Should().Be("10");
        document.TotalAmount.Value.Should().Be(320.50m);
        document.Recipient!.Value.Value.Should().Be(SampleData.RecipientCnpj);
    }

    [Test]
    [Property("Requisito", "002/FR-009")]
    [Property("Requisito", "002/FR-015")]
    public void Le_a_nfse_e_usa_a_emissao_da_nota_e_nao_a_da_dps()
    {
        var sample = new NfseSample();

        var document = ReadOk(sample.Build());

        document.Type.Should().Be(DocumentType.Nfse);
        document.AccessKey.Value.Should().Be(sample.Key);
        document.IssuedAt.Should().Be(DateTimeOffset.Parse("2026-05-11T02:10:00-03:00", CultureInfo.InvariantCulture));
        document.Recipient!.Value.IsCpf.Should().BeTrue();
        document.TotalAmount.Value.Should().Be(800.00m);
    }

    [Test]
    [Property("Requisito", "002/FR-014")]
    public void Participante_ausente_ou_estrangeiro_fica_sem_documento()
    {
        ReadOk(new NfeSample { Recipient = null }.Build()).Recipient.Should().BeNull();
        ReadOk(new NfeSample { Recipient = null, RecipientForeignId = "PASS123" }.Build()).Recipient.Should().BeNull();
        ReadOk(new CteSample { Recipient = "00000000000000" }.Build()).Recipient.Should().BeNull();
        ReadOk(new NfseSample { Taker = null }.Build()).Recipient.Should().BeNull();
    }

    [Test]
    [Property("Requisito", "002/FR-013")]
    public void Aceita_pessoa_fisica_e_cnpj_alfanumerico()
    {
        var cpfIssuer = ReadOk(new NfeSample { Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf }.Build());
        var alpha = ReadOk(new NfeSample { Issuer = SampleData.AlphanumericCnpj }.Build());

        cpfIssuer.Issuer.IsCpf.Should().BeTrue();
        cpfIssuer.Recipient!.Value.IsCpf.Should().BeTrue();
        cpfIssuer.AccessKey.ContainsCpf.Should().BeTrue();
        alpha.Issuer.Value.Should().Be(SampleData.AlphanumericCnpj);
    }

    [Test]
    [Property("Requisito", "002/FR-017")]
    public void O_emitente_e_o_emit_mesmo_quando_a_dps_foi_emitida_pelo_tomador()
    {
        var xml = new NfseSample().Build().Replace("<tpEmit>1</tpEmit>", "<tpEmit>2</tpEmit>", StringComparison.Ordinal);

        ReadOk(xml).Issuer.Value.Should().Be(SampleData.IssuerCnpj);
    }

    [Test]
    [Property("Requisito", "002/FR-016")]
    public void Aceita_chave_com_digito_errado_e_divergente_do_emitente()
    {
        var wrongDigit = new NfeSample { AccessKey = new NfeSample().Key[..43] + "0" };
        var divergent = new NfeSample { AccessKey = new NfeSample { Issuer = SampleData.RecipientCnpj }.Key };

        ReadOk(wrongDigit.Build()).Should().NotBeNull();
        ReadOk(divergent.Build()).AccessKey.Value.Should().Be(divergent.Key);
    }

    [Test]
    [Property("Requisito", "002/FR-016")]
    public void Aceita_xml_sem_assinatura_sem_protocolo_e_sem_versao()
    {
        var xml = new NfeSample().Build().Replace(" versao=\"4.00\"", string.Empty, StringComparison.Ordinal);

        ReadOk(xml).Should().NotBeNull();
    }

    [Test]
    [Property("Requisito", "002/FR-009")]
    public void Le_o_xml_com_declaracao_de_codificacao_e_acentos()
    {
        var xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>" + new NfeSample().Build().Replace("Empresa Exemplo", "Empresa Ação", StringComparison.Ordinal);

        ReadOk(xml).Should().NotBeNull();
    }

    [Test]
    [Property("Requisito", "002/FR-009")]
    public void Xml_mal_formado_responde_xml_malformado()
    {
        ReadError("<nfeProc><NFe>").Code.Should().Be("xml.malformado");
        ReadError(string.Empty).Code.Should().Be("xml.malformado");
        ReadError("isto não é xml").Code.Should().Be("xml.malformado");
    }

    [Test]
    [Property("Requisito", "002/FR-012")]
    public void Dtd_e_entidade_externa_respondem_xml_dtd_proibido_sem_resolver_nada()
    {
        var withDtd = "<!DOCTYPE nfeProc [<!ENTITY x SYSTEM \"file:///etc/passwd\">]>" + new NfeSample().Build();
        var billionLaughs = "<!DOCTYPE a [<!ENTITY b \"bbbbbbbbbb\"><!ENTITY c \"&b;&b;&b;&b;&b;\">]><a>&c;</a>";

        ReadError(withDtd).Code.Should().Be("xml.dtd_proibido");
        ReadError(billionLaughs).Code.Should().Be("xml.dtd_proibido");
    }

    [Test]
    [Property("Requisito", "002/FR-009")]
    public void Raiz_ou_namespace_desconhecidos_respondem_xml_raiz_desconhecida()
    {
        ReadError(new NfeSample { Root = "procEventoNFe" }.Build()).Code.Should().Be("xml.raiz_desconhecida");
        ReadError(new NfeSample { Namespace = "http://exemplo.com/outro" }.Build()).Code.Should().Be("xml.raiz_desconhecida");
        ReadError(new CteSample { Root = "cteOSProc" }.Build()).Code.Should().Be("xml.raiz_desconhecida");
        ReadError("<foo/>").Code.Should().Be("xml.raiz_desconhecida");
    }

    [Test]
    [Property("Requisito", "002/FR-010")]
    public void Modelo_diferente_do_aceito_responde_xml_modelo_nao_aceito()
    {
        ReadError(new NfeSample { Model = "65" }.Build()).Code.Should().Be("xml.modelo_nao_aceito");
        ReadError(new CteSample { Model = "67" }.Build()).Code.Should().Be("xml.modelo_nao_aceito");
    }

    [TestCase("<serie>1</serie>", "")]
    [TestCase("<nNF>123</nNF>", "")]
    [TestCase("<dhEmi>2026-05-10T14:30:00-03:00</dhEmi>", "")]
    [TestCase("<vNF>1500.00</vNF>", "")]
    [TestCase("<mod>55</mod>", "")]
    [TestCase("<UF>PE</UF>", "")]
    [Property("Requisito", "002/FR-011")]
    public void Campo_obrigatorio_ausente_responde_campo_ausente_citando_o_caminho(string remove, string with)
    {
        var xml = XmlMutations.Replace(new NfeSample().Build(), remove, with);

        var error = ReadError(xml);

        error.Code.Should().Be("xml.campo_ausente");
        error.Message.Should().Contain("NFe/infNFe/");
    }

    [TestCase("<serie>1</serie>", "<serie>01</serie>")]
    [TestCase("<serie>1</serie>", "<serie>1000</serie>")]
    [TestCase("<nNF>123</nNF>", "<nNF>0123</nNF>")]
    [TestCase("<nNF>123</nNF>", "<nNF>1234567890</nNF>")]
    [TestCase("<dhEmi>2026-05-10T14:30:00-03:00</dhEmi>", "<dhEmi>2026-05-10T14:30:00Z</dhEmi>")]
    [TestCase("<dhEmi>2026-05-10T14:30:00-03:00</dhEmi>", "<dhEmi>2026-05-10</dhEmi>")]
    [TestCase("<dhEmi>2026-05-10T14:30:00-03:00</dhEmi>", "<dhEmi>2026-05-10T14:30:00.123-03:00</dhEmi>")]
    [TestCase("<dhEmi>2026-05-10T14:30:00-03:00</dhEmi>", "<dhEmi>2026-05-10T14:30:00-03:30</dhEmi>")]
    [TestCase("<vNF>1500.00</vNF>", "<vNF>1500,00</vNF>")]
    [TestCase("<vNF>1500.00</vNF>", "<vNF>-1.00</vNF>")]
    [TestCase("<UF>PE</UF>", "<UF>XX</UF>")]
    [Property("Requisito", "002/FR-011")]
    public void Campo_fora_do_formato_responde_campo_invalido_sem_citar_o_valor(string original, string replacement)
    {
        var sample = new NfeSample().Build();

        var error = ReadError(XmlMutations.Replace(sample, original, replacement));

        error.Code.Should().Be("xml.campo_invalido");
        error.Message.Should().Contain("NFe/infNFe/");
        var value = replacement[(replacement.IndexOf('>', StringComparison.Ordinal) + 1)..replacement.LastIndexOf('<')];
        error.Message.Should().NotContain(value);
    }

    [Test]
    [Property("Requisito", "002/FR-011")]
    public void Chave_com_formato_errado_ou_de_outro_tipo_responde_campo_invalido()
    {
        var sample = new NfeSample();
        var shortKey = XmlMutations.Replace(sample.Build(), "Id=\"NFe" + sample.Key + "\"", "Id=\"NFe" + sample.Key[..40] + "\"");
        var noPrefix = XmlMutations.Replace(sample.Build(), "Id=\"NFe", "Id=\"CTe");

        ReadError(shortKey).Code.Should().Be("xml.campo_invalido");
        ReadError(noPrefix).Code.Should().Be("xml.campo_invalido");
    }

    [Test]
    [Property("Requisito", "002/FR-011")]
    public void Cnpj_ou_cpf_com_pontuacao_ou_minusculo_responde_campo_invalido()
    {
        var xml = new NfeSample().Build();

        ReadError(XmlMutations.Replace(xml, SampleData.IssuerCnpj, "11.222.333/0001-81")).Code.Should().Be("xml.campo_invalido");
        ReadError(XmlMutations.Replace(xml, "<CNPJ>" + SampleData.RecipientCnpj + "</CNPJ>", "<CNPJ>1234567800019</CNPJ>")).Code.Should().Be("xml.campo_invalido");
    }

    [Test]
    [Property("Requisito", "002/FR-011")]
    public void Valor_da_nfse_aceita_15_inteiros_e_a_nfe_recusa_14()
    {
        ReadOk(new NfseSample { Total = "99999999999999.99" }.Build()).Should().NotBeNull();
        ReadError(new NfeSample { Total = "99999999999999.99" }.Build()).Code.Should().Be("xml.campo_invalido");
    }

    [Test]
    [Property("Requisito", "002/FR-014")]
    public void A_mensagem_de_erro_nunca_traz_cpf_cnpj_nem_chave()
    {
        var sample = new NfeSample { Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf };
        var error = ReadError(XmlMutations.Replace(sample.Build(), "<vNF>1500.00</vNF>", "<vNF>x</vNF>"));

        error.Message.Should().NotContain(SampleData.IssuerCpf).And.NotContain(SampleData.PersonCpf).And.NotContain(sample.Key);
    }
}
