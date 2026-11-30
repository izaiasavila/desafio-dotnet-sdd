using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

/// <summary>
/// A chave de busca pertence ao banco: com a mesma chave, depois de reiniciar a API, o reenvio e a busca por CPF e
/// CNPJ continuam funcionando; com outra chave, não (por isso o aviso do README).
/// </summary>
public sealed class SearchKeyRestartTests
{
    private static readonly string Token = TestTokens.WithScopes("documents:read", "documents:write");

    private static async Task<HttpResponseMessage> UploadAsync(HttpClient client, string xml)
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes(xml));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/xml");
        content.Add(file, "file", "documento.xml");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/documents") { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);

        return await client.SendAsync(request);
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    private static async Task<int> FoundAsync(HttpClient client, string query)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/documents?{query}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        var response = await client.SendAsync(request);

        return (await JsonAsync(response)).GetProperty("totalItems").GetInt32();
    }

    private static readonly string[] Samples =
    [
        new NfeSample { Issuer = SampleData.IssuerCnpj, Recipient = SampleData.RecipientCnpj, Number = "11" }.Build(),
        new NfeSample { Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf, Number = "12" }.Build(),
    ];

    [Test]
    [Property("Requisito", "005/FR-018")]
    [Property("Requisito", "005/SC-004")]
    public async Task Com_a_mesma_chave_o_reenvio_e_a_busca_continuam_funcionando_depois_do_reinicio()
    {
        await using var database = await TestDatabase.CreateAsync();
        var ids = new List<Guid>();

        using (var before = new ApiFactory(database.ConnectionString))
        {
            using var client = before.CreateClient();

            foreach (var xml in Samples)
            {
                var response = await UploadAsync(client, xml);
                response.StatusCode.Should().Be(HttpStatusCode.Created);
                ids.Add((await JsonAsync(response)).GetProperty("id").GetGuid());
            }
        }

        using var after = new ApiFactory(database.ConnectionString);
        using var restarted = after.CreateClient();

        for (var index = 0; index < Samples.Length; index++)
        {
            var again = await UploadAsync(restarted, Samples[index]);

            again.StatusCode.Should().Be(HttpStatusCode.OK, $"o documento {index} já existia");
            (await JsonAsync(again)).GetProperty("id").GetGuid().Should().Be(ids[index]);
        }

        (await FoundAsync(restarted, $"issuer={SampleData.IssuerCnpj}")).Should().Be(1);
        (await FoundAsync(restarted, $"issuer={SampleData.IssuerCpf}")).Should().Be(1);
        (await FoundAsync(restarted, $"recipient={SampleData.RecipientCnpj}")).Should().Be(1);
        (await FoundAsync(restarted, $"recipient={SampleData.PersonCpf}")).Should().Be(1);
    }

    [Test]
    [Property("Requisito", "005/FR-018")]
    [Property("Requisito", "005/FR-019")]
    public async Task Controle_negativo_com_outra_chave_de_busca_o_reenvio_duplica_e_a_busca_nao_acha()
    {
        await using var database = await TestDatabase.CreateAsync();

        using (var before = new ApiFactory(database.ConnectionString))
        {
            using var client = before.CreateClient();
            (await UploadAsync(client, Samples[0])).StatusCode.Should().Be(HttpStatusCode.Created);
        }

        var otherKey = new Dictionary<string, string?> { ["Encryption:IndexKey"] = Convert.ToBase64String(new byte[32].Select((_, index) => (byte)(index + 1)).ToArray()) };
        using var after = new ApiFactory(database.ConnectionString, configuration: otherKey);
        using var restarted = after.CreateClient();

        (await UploadAsync(restarted, Samples[0])).StatusCode.Should().Be(HttpStatusCode.Created, "a chave de acesso passou a ter outro valor de busca e o índice único não a reconhece");
        (await FoundAsync(restarted, $"issuer={SampleData.IssuerCnpj}")).Should().Be(1, "só o documento gravado com a chave nova é achado pela busca");
    }
}
