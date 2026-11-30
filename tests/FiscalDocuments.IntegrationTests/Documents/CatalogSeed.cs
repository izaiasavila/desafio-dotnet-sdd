using System.Globalization;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.IntegrationTests.Documents;

/// <summary>Um documento que o catálogo enviou, com o que os testes precisam conferir.</summary>
public sealed record SeededDocument(
    Guid Id,
    string Type,
    string IssuerUf,
    string IssueDate,
    string IssuerDocument,
    string? RecipientDocument,
    string AccessKey,
    string Xml,
    int Number);

/// <summary>
/// Envia pela API um conjunto de 36 documentos de três tipos, quatro UFs, quatro dias, emitentes pessoa
/// física e jurídica, e segundo participante pessoa física, jurídica ou ausente, e devolve o que enviou.
/// </summary>
public static class CatalogSeed
{
    public const int Count = 36;

    /// <summary>O documento emitido às 22h30 de 10/05 com fuso -03:00, que em UTC já é dia 11.</summary>
    public const int LateEveningNumber = 7;

    /// <summary>O documento cujo segundo participante é o CNPJ do emitente dos demais.</summary>
    public const int RoleSwapNumber = 8;

    private static readonly string[] Ufs = ["PE", "SP", "RJ", "MG"];

    public static async Task<IReadOnlyList<SeededDocument>> SendAsync(Func<string, Task<HttpResponseMessage>> upload)
    {
        var result = new List<SeededDocument>();

        for (var number = 1; number <= Count; number++)
        {
            var type = (number % 3) switch { 1 => "Nfe", 2 => "Cte", _ => "Nfse" };
            var uf = Ufs[number % Ufs.Length];
            var day = 8 + (number % 4);
            var issuedAt = number == LateEveningNumber
                ? "2026-05-10T22:30:00-03:00"
                : string.Create(CultureInfo.InvariantCulture, $"2026-05-{day:00}T10:00:00-03:00");
            var issuer = number % 6 == 0 ? SampleData.IssuerCpf : SampleData.IssuerCnpj;
            var recipient = number == RoleSwapNumber
                ? SampleData.IssuerCnpj
                : (number % 5) switch { 0 => null, 1 => SampleData.PersonCpf, _ => SampleData.RecipientCnpj };
            var numberText = number.ToString(CultureInfo.InvariantCulture);

            var (xml, key) = type switch
            {
                "Nfe" => Build(new NfeSample { Number = numberText, IssuerUf = uf, IssuedAt = issuedAt, Issuer = issuer, Recipient = recipient }),
                "Cte" => Build(new CteSample { Number = numberText, IssuerUf = uf, IssuedAt = issuedAt, Issuer = issuer, Recipient = recipient }),
                _ => Build(new NfseSample { Number = numberText, IssuerUf = uf, ProcessedAt = issuedAt, DpsIssuedAt = issuedAt, Issuer = issuer, Taker = recipient }),
            };

            var response = await upload(xml);
            response.IsSuccessStatusCode.Should().BeTrue($"o documento {number} do catálogo");
            var body = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

            result.Add(new SeededDocument(
                body.GetProperty("id").GetGuid(), type, uf, issuedAt[..10], issuer, recipient, key, xml, number));
        }

        return result;
    }

    private static (string Xml, string Key) Build(NfeSample sample) => (sample.Build(), sample.Key);

    private static (string Xml, string Key) Build(CteSample sample) => (sample.Build(), sample.Key);

    private static (string Xml, string Key) Build(NfseSample sample) => (sample.Build(), sample.Key);
}
