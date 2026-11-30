using System.Globalization;
using FiscalDocuments.Tests.Shared;

namespace FiscalDocuments.LoadSeed;

/// <summary>Um documento fictício da massa inicial, com o que os testes e a carga conferem.</summary>
public sealed record GeneratedDocument(
    int Index,
    string Type,
    string Xml,
    string IssuerUf,
    string IssueDate,
    string Issuer,
    string? Recipient,
    string Total);

/// <summary>
/// Gera a massa inicial da carga a partir de uma semente: a mesma semente e o mesmo índice dão o mesmo documento
/// (specs/005-qualidade-e-performance/research.md, R3). Tudo é fictício: os CPFs e CNPJs só têm dígito verificador válido.
/// </summary>
public static class MassGenerator
{
    public const int DefaultSeed = 20261130;

    /// <summary>Quantos emitentes diferentes a massa tem.</summary>
    public const int IssuerPoolSize = 6000;

    /// <summary>O dia (data local de emissão) em que a carga envia documentos novos. Nenhum da massa cai nele.</summary>
    public const string LoadDay = "2027-01-15";

    private static readonly string[] Ufs =
    [
        "SP", "SP", "SP", "RJ", "RJ", "MG", "MG", "PE", "PE", "BA", "RS", "PR", "SC", "CE", "GO", "DF", "PA",
    ];

    public static IEnumerable<GeneratedDocument> Generate(int count, int seed = DefaultSeed) =>
        Enumerable.Range(0, count).Select(index => Create(index, seed));

    public static GeneratedDocument Create(int index, int seed = DefaultSeed)
    {
        var random = new Random(unchecked((seed * 31) + index));

        var type = random.NextDouble() switch
        {
            < 0.70 => "Nfe",
            < 0.90 => "Cte",
            _ => "Nfse",
        };

        var issuerNumber = random.Next(IssuerPoolSize);
        var issuer = issuerNumber % 2 == 0
            ? CheckDigits.Cnpj((10_000_000 + issuerNumber).ToString("D8", CultureInfo.InvariantCulture) + "0001")
            : CheckDigits.Cpf((100_000_000 + issuerNumber).ToString(CultureInfo.InvariantCulture));

        string? recipient = null;

        if (random.NextDouble() >= 0.05)
        {
            var recipientNumber = random.Next(IssuerPoolSize);
            recipient = random.Next(2) == 0
                ? CheckDigits.Cnpj((20_000_000 + recipientNumber).ToString("D8", CultureInfo.InvariantCulture) + "0001")
                : CheckDigits.Cpf((200_000_000 + recipientNumber).ToString(CultureInfo.InvariantCulture));
        }

        var uf = Ufs[random.Next(Ufs.Length)];
        var day = 1 + random.Next(30);
        var date = $"2026-04-{day:D2}";
        var moment = $"{date}T{8 + random.Next(11):D2}:{random.Next(60):D2}:00-03:00";
        var cents = 1000 + random.Next(0, 998_999);
        var total = $"{cents / 100}.{cents % 100:D2}";
        var number = (index + 1).ToString(CultureInfo.InvariantCulture);

        var xml = type switch
        {
            "Nfe" => new NfeSample { Number = number, IssuedAt = moment, Issuer = issuer, IssuerUf = uf, Recipient = recipient, Total = total }.Build(),
            "Cte" => new CteSample { Number = number, IssuedAt = moment, Issuer = issuer, IssuerUf = uf, Recipient = recipient, Total = total }.Build(),
            _ => new NfseSample { Number = number, ProcessedAt = moment, DpsIssuedAt = moment, Issuer = issuer, IssuerUf = uf, Taker = recipient, Total = total }.Build(),
        };

        return new GeneratedDocument(index, type, xml, uf, date, issuer, recipient, total);
    }
}
