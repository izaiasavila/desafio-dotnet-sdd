using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed partial class ExampleFilesTests : DocumentsApiTestBase
{
    private static readonly string[] Files = ["nfe.xml", "cte.xml", "nfse.xml"];

    [GeneratedRegex("<(CPF|CNPJ)>([^<]+)</\\1>")]
    private static partial Regex DocumentPattern();

    private static string ExamplePath(string name)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "docs", "exemplos")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("docs/exemplos não encontrado."), "docs", "exemplos", name);
    }

    [SetUp]
    public Task CleanAsync() => ClearAsync();

    [TestCaseSource(nameof(Files))]
    [Property("Requisito", "002/FR-030")]
    [Property("Requisito", "002/SC-001")]
    public async Task Cada_exemplo_e_aceito_com_201_e_o_reenvio_responde_200(string file)
    {
        var xml = await File.ReadAllTextAsync(ExamplePath(file));

        var first = await UploadAsync(xml);
        var second = await UploadAsync(xml);

        first.StatusCode.Should().Be(HttpStatusCode.Created);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        (await JsonAsync(second)).GetProperty("id").GetGuid().Should().Be((await JsonAsync(first)).GetProperty("id").GetGuid());
    }

    [TestCaseSource(nameof(Files))]
    [Property("Requisito", "002/FR-030")]
    public async Task A_chave_tem_composicao_e_digito_verificador_corretos(string file)
    {
        var xml = XDocument.Parse(await File.ReadAllTextAsync(ExamplePath(file)));
        var id = xml.Descendants().First(e => e.Attribute("Id") is not null).Attribute("Id")!.Value;
        var key = id[(file == "nfse.xml" ? 3 : 3)..];

        CheckDigits.Mod11(key[..^1]).Should().Be(key);
        key.Length.Should().Be(file == "nfse.xml" ? 50 : 44);

        if (file != "nfse.xml")
        {
            var cnpj = xml.Descendants().First(e => e.Name.LocalName == "emit").Elements().First(e => e.Name.LocalName is "CNPJ" or "CPF").Value;
            key.Substring(6, 14).Should().Be(cnpj.PadLeft(14, '0'));
        }
    }

    [Test]
    [Property("Requisito", "002/FR-030")]
    public async Task Todo_cpf_e_cnpj_tem_digito_valido_e_ha_pessoa_fisica_em_ao_menos_um()
    {
        var personCount = 0;

        foreach (var file in Files)
        {
            foreach (Match match in DocumentPattern().Matches(await File.ReadAllTextAsync(ExamplePath(file))))
            {
                var number = match.Groups[2].Value;

                if (match.Groups[1].Value == "CPF")
                {
                    personCount++;
                    CheckDigits.Cpf(number[..9]).Should().Be(number);
                }
                else
                {
                    CheckDigits.Cnpj(number[..12]).Should().Be(number);
                }
            }
        }

        personCount.Should().BeGreaterThan(0);
    }

    [Test]
    [Property("Requisito", "002/FR-030")]
    public async Task A_nfse_tem_dhproc_em_dia_diferente_do_dhemi_da_dps()
    {
        var xml = XDocument.Parse(await File.ReadAllTextAsync(ExamplePath("nfse.xml")));
        string Text(string name) => xml.Descendants().First(e => e.Name.LocalName == name).Value;

        Text("dhProc")[..10].Should().NotBe(Text("dhEmi")[..10]);
    }
}
