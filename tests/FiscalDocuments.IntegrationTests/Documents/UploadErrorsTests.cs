using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class UploadErrorsTests : DocumentsApiTestBase
{
    private const int OneMiB = 1_048_576;

    [SetUp]
    public Task CleanAsync() => ClearAsync();

    private static string PaddedTo(int bytes)
    {
        var xml = new NfeSample().Build();
        var padding = bytes - Encoding.UTF8.GetByteCount(xml);

        return xml + new string(' ', padding);
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task Arquivo_de_exatamente_1_mib_valido_e_aceito()
    {
        var response = await UploadAsync(PaddedTo(OneMiB));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task Arquivo_acima_de_1_mib_responde_413_sem_gravar()
    {
        var response = await UploadAsync(PaddedTo(OneMiB + 1));
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        body.GetProperty("code").GetString().Should().Be("envio.arquivo_grande_demais");
        (await CountAsync("documents")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task Corpo_muito_acima_do_limite_tambem_responde_413()
    {
        var response = await SendAsync(Multipart(new byte[OneMiB * 3]), WriteToken);

        response.StatusCode.Should().Be(HttpStatusCode.RequestEntityTooLarge);
        (await CountAsync("documents")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task Envio_que_nao_e_multipart_responde_415()
    {
        using var content = new StringContent(new NfeSample().Build(), Encoding.UTF8, "application/xml");

        var response = await SendAsync(content, WriteToken);
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        body.GetProperty("code").GetString().Should().Be("envio.nao_multipart");
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task Multipart_quebrado_responde_400_e_nao_500()
    {
        using var content = new StringContent("isto não é um corpo multipart", Encoding.UTF8);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("multipart/form-data; boundary=limite");

        var response = await SendAsync(content, WriteToken);
        var text = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        text.Should().Contain("envio.multipart_invalido");
        (await CountAsync("documents")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task Sem_o_campo_file_responde_400()
    {
        var response = await SendAsync(Multipart(new NfeSample().Build(), fieldName: "outro"), WriteToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await JsonAsync(response)).GetProperty("code").GetString().Should().Be("envio.arquivo_ausente");
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task Campo_file_vazio_responde_400()
    {
        var response = await SendAsync(Multipart(Array.Empty<byte>()), WriteToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await JsonAsync(response)).GetProperty("code").GetString().Should().Be("envio.arquivo_vazio");
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task Mais_de_um_campo_file_responde_400()
    {
        using var content = Multipart(new NfeSample().Build());
        content.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(new CteSample().Build())), "file", "outro.xml");

        var response = await SendAsync(content, WriteToken);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await JsonAsync(response)).GetProperty("code").GetString().Should().Be("envio.mais_de_um_arquivo");
        (await CountAsync("documents")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "002/FR-018")]
    public async Task O_tipo_de_conteudo_da_parte_nao_e_conferido()
    {
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(new NfeSample().Build()));
        file.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        content.Add(file, "file", "documento.txt");

        var response = await SendAsync(content, WriteToken);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [TestCase("<nfeProc><NFe>", "xml.malformado")]
    [TestCase("<!DOCTYPE a [<!ENTITY x SYSTEM \"file:///etc/hosts\">]><a>&x;</a>", "xml.dtd_proibido")]
    [TestCase("<foo/>", "xml.raiz_desconhecida")]
    [Property("Requisito", "002/FR-010")]
    [Property("Requisito", "002/FR-012")]
    [Property("Requisito", "002/SC-003")]
    public async Task Xml_recusado_responde_422_com_o_code_e_nada_e_gravado(string xml, string code)
    {
        var response = await UploadAsync(xml);
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        body.GetProperty("code").GetString().Should().Be(code);
        body.GetProperty("traceId").GetString().Should().NotBeNullOrEmpty();
        (await CountAsync("documents")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "002/FR-011")]
    public async Task Campo_invalido_cita_o_caminho_e_nunca_o_valor()
    {
        var sample = new NfeSample { Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf };
        var xml = XmlMutations.Replace(sample.Build(), "<vNF>1500.00</vNF>", "<vNF>1500.001</vNF>");

        var response = await UploadAsync(xml);
        var text = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        text.Should().Contain("NFe/infNFe/total/ICMSTot/vNF").And.Contain("xml.campo_invalido");
        text.Should().NotContain("1500.001").And.NotContain(SampleData.IssuerCpf).And.NotContain(SampleData.PersonCpf).And.NotContain(sample.Key);
        (await CountAsync("documents")).Should().Be(0);
    }
}
