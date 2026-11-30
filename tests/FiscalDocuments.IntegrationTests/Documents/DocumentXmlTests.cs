using System.Net;
using System.Security.Cryptography;
using System.Text;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class DocumentXmlTests : DocumentsApiTestBase
{
    private const int OneMiB = 1_048_576;

    private async Task<Guid> UploadOkAsync(string xml)
    {
        var response = await UploadAsync(xml);
        response.IsSuccessStatusCode.Should().BeTrue();

        return (await JsonAsync(response)).GetProperty("id").GetGuid();
    }

    private static string PaddedNfe(int bytes)
    {
        var xml = new NfeSample { Number = "5099" }.Build();

        return xml + new string(' ', bytes - Encoding.UTF8.GetByteCount(xml));
    }

    [Test]
    [Property("Requisito", "003/FR-009")]
    [Property("Requisito", "003/SC-003")]
    public async Task O_xml_baixado_e_identico_ao_enviado_nos_tres_tipos_e_num_arquivo_de_1_mib()
    {
        var xmls = new[]
        {
            new NfeSample { Number = "5001", Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf }.Build() + "<!-- ação -->",
            new CteSample { Number = "5001" }.Build(),
            new NfseSample { Number = "5001" }.Build(),
            PaddedNfe(OneMiB),
        };

        foreach (var xml in xmls)
        {
            var id = await UploadOkAsync(xml);

            var response = await GetAsync($"/api/documents/{id}/xml", XmlToken);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            (await response.Content.ReadAsByteArrayAsync()).Should().Equal(Encoding.UTF8.GetBytes(xml));
        }
    }

    [Test]
    [Property("Requisito", "003/FR-009")]
    [Property("Requisito", "003/FR-026")]
    public async Task A_resposta_e_application_xml_com_o_arquivo_id_xml_e_sem_cache()
    {
        var id = await UploadOkAsync(new NfeSample { Number = "5002" }.Build());

        var response = await GetAsync($"/api/documents/{id}/xml", XmlToken);

        response.Content.Headers.ContentType!.MediaType.Should().Be("application/xml");
        response.Content.Headers.ContentDisposition!.FileName.Should().Be($"{id}.xml");
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
    }

    [Test]
    [Property("Requisito", "003/FR-009")]
    public async Task Com_documents_read_sem_documents_xml_responde_403_e_sem_token_401()
    {
        var id = await UploadOkAsync(new NfeSample { Number = "5003" }.Build());

        (await GetAsync($"/api/documents/{id}/xml", ReadToken)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await RequestAsync(HttpMethod.Get, $"/api/documents/{id}/xml", token: null, content: null, ifMatch: null, client: null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Test]
    [Property("Requisito", "003/FR-009")]
    public async Task Inexistente_responde_404_e_excluido_responde_410()
    {
        var id = await UploadOkAsync(new NfeSample { Number = "5004" }.Build());

        (await GetAsync($"/api/documents/{Guid.NewGuid()}/xml", XmlToken)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        await ExecuteAsync("UPDATE documents SET deleted_at = now() WHERE id = @id", ("id", id));

        (await GetAsync($"/api/documents/{id}/xml", XmlToken)).StatusCode.Should().Be(HttpStatusCode.Gone);
    }

    [Test]
    [Property("Requisito", "003/FR-010")]
    public async Task Chave_que_cifrou_fora_da_configuracao_responde_500_sem_detalhe_e_registra_so_o_documento_e_a_chave()
    {
        var sample = new NfeSample { Number = "5005", Issuer = SampleData.IssuerCpf };
        var id = await UploadOkAsync(sample.Build());
        var logs = new CapturingLoggerProvider();
        var otherKeys = new EncryptionKeys("k-nova", new Dictionary<string, byte[]> { ["k-nova"] = RandomNumberGenerator.GetBytes(32) });
        using var factory = new ApiFactory(
            Database.ConnectionString,
            configureServices: services => services.AddLogging(logging => logging.AddProvider(logs)),
            encryption: otherKeys);
        using var client = factory.CreateClient();

        var response = await GetAsync($"/api/documents/{id}/xml", XmlToken, client);
        var text = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
        text.Should().NotContain(TestKeys.ActiveKeyId).And.NotContain(SampleData.IssuerCpf).And.NotContain("não está na configuração");
        var logged = string.Join('\n', logs.Entries);
        logged.Should().Contain(id.ToString()).And.Contain(TestKeys.ActiveKeyId);
        logged.Should().NotContain(SampleData.IssuerCpf).And.NotContain(sample.Key);
    }
}
