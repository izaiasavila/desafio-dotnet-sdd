using System.Net;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class ManagementLogPrivacyTests : DocumentsApiTestBase
{
    private readonly CapturingLoggerProvider _logs = new();

    protected override void ConfigureServices(IServiceCollection services) =>
        services.AddLogging(logging => logging.AddProvider(_logs));

    [Test]
    [Property("Requisito", "003/FR-006")]
    [Property("Requisito", "003/FR-020")]
    [Property("Requisito", "003/FR-021")]
    [Property("Requisito", "003/FR-027")]
    [Property("Requisito", "003/SC-002")]
    public async Task Um_fluxo_completo_nao_deixa_dado_pessoal_nem_segredo_em_log_ou_em_corpo_de_erro_e_deixa_o_registro_de_acesso()
    {
        var person = new NfeSample { Number = "11001", Issuer = SampleData.IssuerCpf, Recipient = SampleData.PersonCpf };
        var id = (await JsonAsync(await UploadAsync(person.Build()))).GetProperty("id").GetGuid();
        var bodies = new List<string>();
        const string secretFilter = "segredo-de-cpf-9999";

        async Task<HttpResponseMessage> Track(Task<HttpResponseMessage> call, bool allowsPersonalData = false)
        {
            var response = await call;
            var text = await response.Content.ReadAsStringAsync();

            if (!allowsPersonalData)
            {
                bodies.Add(text);
            }

            return response;
        }

        await Track(GetAsync($"/api/documents?issuer={SampleData.IssuerCpf}&recipient={SampleData.PersonCpf}"));
        await Track(GetAsync($"/api/documents?issuer={SampleData.IssuerCnpj}&accessKey={person.Key}"));
        await Track(GetAsync($"/api/documents?issuer={secretFilter}"));
        var detail = await Track(GetAsync($"/api/documents/{id}"));
        var etag = ETagOf(detail)!;
        var xml = await Track(GetAsync($"/api/documents/{id}/xml"), allowsPersonalData: true);
        xml.StatusCode.Should().Be(HttpStatusCode.OK);
        await Track(PatchAsync(id, "Reviewed", "\"1\""));
        await Track(PatchRawAsync(id, "{\"status\":\"Reviewed\",\"cpf\":\"" + SampleData.IssuerCpf + "\"}", etag));
        var patched = await Track(PatchAsync(id, "Reviewed", etag));
        await Track(PatchAsync(id, "Reviewed", ETagOf(patched)!));
        await Track(GetAsync($"/api/documents/{Guid.NewGuid()}"));
        await Track(DeleteAsync(id));
        await Track(GetAsync($"/api/documents/{id}"));
        await Track(GetAsync($"/api/documents/{id}/xml"));
        await Track(PatchAsync(id, "Reviewed", etag));
        await Track(UploadAsync(person.Build()));

        var logged = string.Join('\n', _logs.Entries);
        var forbiddenEverywhere = new[]
        {
            SampleData.IssuerCpf, SampleData.PersonCpf, "123.456.789-09", "987.654.321-00", person.Key, secretFilter,
            "Empresa Exemplo", "Cliente Exemplo", "<infNFe",
            Convert.ToBase64String(TestKeys.CipherKey), Convert.ToBase64String(TestKeys.IndexKey),
        };

        foreach (var value in forbiddenEverywhere)
        {
            logged.Should().NotContain(value);
            string.Join('\n', bodies).Should().NotContain(value);
        }

        logged.Should().NotContain(SampleData.IssuerCnpj, "o CNPJ do filtro também não vai para o log");

        logged.Should().Contain("DownloadXml").And.Contain("ReviewDocument").And.Contain("DeleteDocument");
        logged.Split('\n').Where(line => line.Contains("DownloadXml", StringComparison.Ordinal)).Should()
            .OnlyContain(line => line.Contains(id.ToString(), StringComparison.Ordinal) && line.Contains("cliente-de-teste", StringComparison.Ordinal));
    }
}
