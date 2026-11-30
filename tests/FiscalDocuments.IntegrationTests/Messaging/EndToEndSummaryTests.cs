using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Messaging;

public sealed class EndToEndSummaryTests
{
    private static readonly string[] Ufs = ["PE", "SP", "RJ", "MG"];

    [Test]
    [Property("Requisito", "004/FR-011")]
    [Property("Requisito", "004/SC-001")]
    public async Task Duzentos_documentos_enviados_pela_api_entram_todos_no_resumo_cada_um_uma_vez()
    {
        await using var database = await TestDatabase.CreateAsync();
        using var api = new ApiFactory(database.ConnectionString);
        using var client = api.CreateClient();
        var write = TestTokens.WithScopes("documents:write");
        var expected = new Dictionary<(string Date, string Type, string Uf), (long Count, decimal Amount)>();

        for (var n = 1; n <= 200; n++)
        {
            var type = (n % 3) switch { 0 => "Nfe", 1 => "Cte", _ => "Nfse" };
            var uf = Ufs[n % Ufs.Length];
            var date = string.Create(CultureInfo.InvariantCulture, $"2026-05-{8 + (n % 4):00}");
            var issuedAt = date + "T10:00:00-03:00";
            var number = n.ToString(CultureInfo.InvariantCulture);
            var amount = decimal.Parse(string.Create(CultureInfo.InvariantCulture, $"{n}.{n % 100:00}"), CultureInfo.InvariantCulture);
            var total = amount.ToString("0.00", CultureInfo.InvariantCulture);
            var xml = type switch
            {
                "Nfe" => new NfeSample { Number = number, IssuerUf = uf, IssuedAt = issuedAt, Total = total }.Build(),
                "Cte" => new CteSample { Number = number, IssuerUf = uf, IssuedAt = issuedAt, Total = total }.Build(),
                _ => new NfseSample { Number = number, IssuerUf = uf, ProcessedAt = issuedAt, DpsIssuedAt = issuedAt, Total = total }.Build(),
            };

            using var content = new MultipartFormDataContent();
            content.Add(new ByteArrayContent(Encoding.UTF8.GetBytes(xml)), "file", "documento.xml");
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/documents") { Content = content };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", write);
            (await client.SendAsync(request)).StatusCode.Should().Be(HttpStatusCode.Created, $"documento {n}");

            var key = (date, type, uf);
            var current = expected.GetValueOrDefault(key);
            expected[key] = (current.Count + 1, current.Amount + amount);
        }

        await using var worker = await WorkerTestHost.StartAsync(database.ConnectionString);
        await OutboxTestData.EventuallyAsync(
            async () => await SummaryTestData.TotalCountAsync(database.ConnectionString) == 200,
            TimeSpan.FromSeconds(60));
        await Task.Delay(500);

        var read = TestTokens.WithScopes("documents:read");
        foreach (var date in expected.Keys.Select(k => k.Date).Distinct())
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/summaries?date={date}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", read);
            using var body = JsonDocument.Parse(await (await client.SendAsync(request)).Content.ReadAsStringAsync());

            var items = body.RootElement.GetProperty("items").EnumerateArray()
                .ToDictionary(i => (date, i.GetProperty("type").GetString()!, i.GetProperty("issuerUf").GetString()!), i => (i.GetProperty("documentCount").GetInt64(), i.GetProperty("totalAmount").GetDecimal()));

            items.Should().BeEquivalentTo(expected.Where(e => e.Key.Date == date).ToDictionary(e => e.Key, e => e.Value), $"dia {date}");
        }

        (await SummaryTestData.SummarizedCountAsync(database.ConnectionString)).Should().Be(200);
    }
}
