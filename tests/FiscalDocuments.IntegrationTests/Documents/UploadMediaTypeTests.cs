using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class UploadMediaTypeTests : DocumentsApiTestBase
{
    private static readonly string Xml = new NfeSample().Build();

    [SetUp]
    public Task CleanAsync() => ClearAsync();

    private static ByteArrayContent WithoutType()
    {
        var content = new ByteArrayContent(Encoding.UTF8.GetBytes(Xml));
        content.Headers.ContentType = null;

        return content;
    }

    private static MultipartContent MultipartMixed()
    {
        var content = new MultipartContent("mixed");
        var part = new ByteArrayContent(Encoding.UTF8.GetBytes(Xml));
        part.Headers.ContentDisposition = new ContentDispositionHeaderValue("form-data") { Name = "file", FileName = "documento.xml" };
        content.Add(part);

        return content;
    }

    public static IEnumerable<TestCaseData> NotMultipart()
    {
        yield return new TestCaseData((Func<HttpContent>)(() => new FormUrlEncodedContent([new KeyValuePair<string, string>("file", Xml)]))).SetName("formulario_url_encoded_com_um_campo_file");
        yield return new TestCaseData((Func<HttpContent>)(() => MultipartMixed())).SetName("multipart_mixed");
        yield return new TestCaseData((Func<HttpContent>)(() => new StringContent("{\"file\":\"x\"}", Encoding.UTF8, "application/json"))).SetName("json");
        yield return new TestCaseData((Func<HttpContent>)(() => new StringContent(Xml, Encoding.UTF8, "text/plain"))).SetName("texto_puro");
        yield return new TestCaseData((Func<HttpContent>)(() => WithoutType())).SetName("sem_tipo_de_conteudo");
    }

    [TestCaseSource(nameof(NotMultipart))]
    [Property("Requisito", "005/FR-014")]
    [Property("Requisito", "005/SC-004")]
    public async Task Envio_que_nao_e_multipart_form_data_responde_415_e_nao_grava_nada(Func<HttpContent> content)
    {
        using var body = content();

        var response = await SendAsync(body, WriteToken);
        var json = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        json.GetProperty("code").GetString().Should().Be("envio.nao_multipart");
        (await CountAsync("documents")).Should().Be(0);
        (await CountAsync("document_contents")).Should().Be(0);
        (await CountAsync("outbox_messages")).Should().Be(0);
    }

    [Test]
    [Property("Requisito", "005/FR-014")]
    public async Task O_tipo_e_conferido_antes_do_limite_de_tamanho_e_da_leitura_do_corpo()
    {
        using var big = new StringContent(new string('a', 2 * 1024 * 1024), Encoding.UTF8, "application/x-www-form-urlencoded");

        var response = await SendAsync(big, WriteToken);
        var json = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.UnsupportedMediaType);
        json.GetProperty("code").GetString().Should().Be("envio.nao_multipart");
    }

    [Test]
    [Property("Requisito", "005/FR-014")]
    public async Task Multipart_form_data_com_parametros_e_em_qualquer_caixa_segue_o_fluxo_normal()
    {
        var content = Multipart(Xml);
        var boundary = content.Headers.ContentType!.Parameters.First(parameter => parameter.Name == "boundary").Value!.Trim('"');
        content.Headers.Remove("Content-Type");
        content.Headers.TryAddWithoutValidation("Content-Type", $"MULTIPART/FORM-DATA; boundary={boundary}; charset=utf-8");

        var response = await SendAsync(content, WriteToken);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        (await CountAsync("documents")).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "005/FR-014")]
    public async Task Sem_token_responde_401_e_sem_o_escopo_403_antes_do_415()
    {
        using var first = new FormUrlEncodedContent([new KeyValuePair<string, string>("file", Xml)]);
        using var second = new FormUrlEncodedContent([new KeyValuePair<string, string>("file", Xml)]);

        (await SendAsync(first, token: null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await SendAsync(second, ReadToken)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
