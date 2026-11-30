using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using FiscalDocuments.Infrastructure.Xml;
using FiscalDocuments.LoadSeed;

namespace FiscalDocuments.UnitTests.Load;

public sealed class MassGeneratorTests
{
    private const int Sample = 3000;

    [Test]
    [Property("Requisito", "005/FR-004")]
    public void A_mesma_semente_gera_a_mesma_massa_e_outra_semente_gera_outra()
    {
        var first = MassGenerator.Generate(200).Select(document => document.Xml).ToList();
        var again = MassGenerator.Generate(200).Select(document => document.Xml).ToList();
        var other = MassGenerator.Generate(200, seed: 7).Select(document => document.Xml).ToList();

        again.Should().Equal(first);
        other.Should().NotEqual(first);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public void O_documento_de_um_indice_e_o_mesmo_gerado_sozinho_ou_em_sequencia()
    {
        MassGenerator.Create(150).Xml.Should().Be(MassGenerator.Generate(200).ElementAt(150).Xml);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public void Tem_os_tres_tipos_na_proporcao_e_ao_menos_dez_UFs()
    {
        var documents = MassGenerator.Generate(Sample).ToList();
        var share = (string type) => documents.Count(document => document.Type == type) / (double)Sample;

        share("Nfe").Should().BeInRange(0.65, 0.75);
        share("Cte").Should().BeInRange(0.17, 0.23);
        share("Nfse").Should().BeInRange(0.07, 0.13);
        documents.Select(document => document.IssuerUf).Distinct().Should().HaveCountGreaterThanOrEqualTo(10);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public void Emitentes_e_destinatarios_tem_CPF_e_CNPJ_e_alguns_documentos_nao_tem_destinatario()
    {
        var documents = MassGenerator.Generate(Sample).ToList();

        documents.Count(document => document.Issuer.Length == 11).Should().BeInRange(Sample * 4 / 10, Sample * 6 / 10);
        documents.Count(document => document.Issuer.Length == 14).Should().BeInRange(Sample * 4 / 10, Sample * 6 / 10);
        documents.Count(document => document.Recipient is { Length: 11 }).Should().BeGreaterThan(0);
        documents.Count(document => document.Recipient is { Length: 14 }).Should().BeGreaterThan(0);
        documents.Count(document => document.Recipient is null).Should().BeInRange(Sample / 40, Sample / 10);
        documents.Select(document => document.Issuer).Distinct().Count().Should().BeLessThanOrEqualTo(MassGenerator.IssuerPoolSize);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public void As_emissoes_espalham_30_dias_de_abril_de_2026_e_o_valor_tem_duas_casas()
    {
        var documents = MassGenerator.Generate(Sample).ToList();

        documents.Select(document => document.IssueDate).Distinct().Should().HaveCount(30);
        documents.Should().OnlyContain(document => string.CompareOrdinal(document.IssueDate, "2026-04-01") >= 0 && string.CompareOrdinal(document.IssueDate, "2026-04-30") <= 0);
        documents.Should().OnlyContain(document => Regex.IsMatch(document.Total, @"^[0-9]{2,4}\.[0-9]{2}$"));
        documents.Select(document => decimal.Parse(document.Total, CultureInfo.InvariantCulture)).Should().OnlyContain(value => value >= 10.00m && value <= 9999.99m);
    }

    [Test]
    [Property("Requisito", "005/FR-006")]
    public void Nenhum_documento_da_massa_cai_no_dia_dos_envios_da_carga()
    {
        MassGenerator.Generate(Sample).Should().NotContain(document => document.IssueDate == MassGenerator.LoadDay);
    }

    [Test]
    [Property("Requisito", "005/FR-004")]
    public void Todo_XML_passa_pelo_leitor_e_nenhuma_chave_se_repete()
    {
        var reader = new FiscalXmlReader();
        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var document in MassGenerator.Generate(Sample))
        {
            var read = reader.Read(Encoding.UTF8.GetBytes(document.Xml));

            read.Error.Should().BeNull($"o documento {document.Index} ({document.Type}) precisa ser válido");
            read.Document!.Type.ToString().Should().Be(document.Type);
            keys.Add(read.Document.Type + read.Document.AccessKey.Value).Should().BeTrue($"a chave do documento {document.Index} é única");
        }
    }
}
