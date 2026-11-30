using System.Globalization;
using System.Text;

namespace FiscalDocuments.Tests.Shared;

/// <summary>Dígitos verificadores, para os exemplos nascerem com número e chave corretos.</summary>
public static class CheckDigits
{
    public static string Cnpj(string base12)
    {
        var first = CnpjDigit(base12, [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);
        var second = CnpjDigit(base12 + first, [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]);

        return $"{base12}{first}{second}";
    }

    public static string Cpf(string base9)
    {
        var first = CpfDigit(base9, 10);
        var second = CpfDigit(base9 + first, 11);

        return $"{base9}{first}{second}";
    }

    /// <summary>Módulo 11 com pesos de 2 a 9, da direita para a esquerda, acrescentado ao final.</summary>
    public static string Mod11(string value)
    {
        var sum = 0;
        var weight = 2;

        for (var i = value.Length - 1; i >= 0; i--)
        {
            sum += (value[i] - '0') * weight;
            weight = weight == 9 ? 2 : weight + 1;
        }

        var rest = sum % 11;

        return value + (rest < 2 ? 0 : 11 - rest);
    }

    private static int CnpjDigit(string value, int[] weights)
    {
        var sum = 0;

        for (var i = 0; i < value.Length; i++)
        {
            sum += (value[i] - '0') * weights[i];
        }

        var rest = sum % 11;

        return rest < 2 ? 0 : 11 - rest;
    }

    private static int CpfDigit(string value, int start)
    {
        var sum = 0;

        for (var i = 0; i < value.Length; i++)
        {
            sum += (value[i] - '0') * (start - i);
        }

        var rest = sum * 10 % 11;

        return rest == 10 ? 0 : rest;
    }
}

/// <summary>Dados fictícios dos exemplos. Nada aqui é real.</summary>
public static class SampleData
{
    public static string IssuerCnpj { get; } = CheckDigits.Cnpj("112223330001");

    public static string RecipientCnpj { get; } = CheckDigits.Cnpj("123456780001");

    public static string PersonCpf { get; } = CheckDigits.Cpf("987654321");

    public static string IssuerCpf { get; } = CheckDigits.Cpf("123456789");

    public static string AlphanumericCnpj { get; } = CheckDigits.Cnpj("12ABC34501DE");
}

internal static class KeyParts
{
    private static readonly Dictionary<string, string> StateCodes = new()
    {
        ["PE"] = "26",
        ["SP"] = "35",
        ["RJ"] = "33",
        ["MG"] = "31",
        ["BA"] = "29",
        ["RS"] = "43",
        ["PR"] = "41",
    };

    public static string StateCode(string uf) => StateCodes.GetValueOrDefault(uf, "26");

    public static string YearMonth(string dateTime) => dateTime[2..4] + dateTime[5..7];

    public static string Padded14(string document) => document.PadLeft(14, '0');
}

/// <summary>Uma NF-e modelo 55 de exemplo. Cada propriedade pode ser trocada para montar um caso.</summary>
public sealed record NfeSample
{
    public string Root { get; init; } = "nfeProc";

    public string Namespace { get; init; } = "http://www.portalfiscal.inf.br/nfe";

    public string Model { get; init; } = "55";

    public string Series { get; init; } = "1";

    public string Number { get; init; } = "123";

    public string IssuedAt { get; init; } = "2026-05-10T14:30:00-03:00";

    public string Issuer { get; init; } = SampleData.IssuerCnpj;

    public string IssuerUf { get; init; } = "PE";

    public string? Recipient { get; init; } = SampleData.RecipientCnpj;

    public string? RecipientForeignId { get; init; }

    public string RecipientUf { get; init; } = "SP";

    public string Total { get; init; } = "1500.00";

    public string? AccessKey { get; init; }

    public string Key => AccessKey ?? CheckDigits.Mod11(
        KeyParts.StateCode(IssuerUf) + KeyParts.YearMonth(IssuedAt) + KeyParts.Padded14(Issuer) +
        Model + Series.PadLeft(3, '0') + Number.PadLeft(9, '0') + "1" + "12345678");

    public string Build()
    {
        var issuerTag = Issuer.Length == 11 ? "CPF" : "CNPJ";
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"<{Root} xmlns=\"{Namespace}\" versao=\"4.00\"><NFe><infNFe Id=\"NFe{Key}\">");
        builder.Append(CultureInfo.InvariantCulture, $"<ide><mod>{Model}</mod><serie>{Series}</serie><nNF>{Number}</nNF><dhEmi>{IssuedAt}</dhEmi></ide>");
        builder.Append(CultureInfo.InvariantCulture, $"<emit><{issuerTag}>{Issuer}</{issuerTag}><xNome>Empresa Exemplo</xNome><enderEmit><UF>{IssuerUf}</UF></enderEmit></emit>");

        if (RecipientForeignId is not null)
        {
            builder.Append(CultureInfo.InvariantCulture, $"<dest><idEstrangeiro>{RecipientForeignId}</idEstrangeiro><xNome>Cliente Exterior</xNome><enderDest><UF>EX</UF></enderDest></dest>");
        }
        else if (Recipient is not null)
        {
            var tag = Recipient.Length == 11 ? "CPF" : "CNPJ";
            builder.Append(CultureInfo.InvariantCulture, $"<dest><{tag}>{Recipient}</{tag}><xNome>Cliente Exemplo</xNome><enderDest><UF>{RecipientUf}</UF></enderDest></dest>");
        }

        builder.Append(CultureInfo.InvariantCulture, $"<total><ICMSTot><vNF>{Total}</vNF></ICMSTot></total></infNFe></NFe></{Root}>");

        return builder.ToString();
    }
}

/// <summary>Um CT-e modelo 57 de exemplo.</summary>
public sealed record CteSample
{
    public string Root { get; init; } = "cteProc";

    public string Namespace { get; init; } = "http://www.portalfiscal.inf.br/cte";

    public string Model { get; init; } = "57";

    public string Series { get; init; } = "1";

    public string Number { get; init; } = "10";

    public string IssuedAt { get; init; } = "2026-05-10T14:30:00-03:00";

    public string Issuer { get; init; } = SampleData.IssuerCnpj;

    public string IssuerUf { get; init; } = "PE";

    public string? Recipient { get; init; } = SampleData.RecipientCnpj;

    public string RecipientUf { get; init; } = "SP";

    public string Total { get; init; } = "320.50";

    public string? AccessKey { get; init; }

    public string Key => AccessKey ?? CheckDigits.Mod11(
        KeyParts.StateCode(IssuerUf) + KeyParts.YearMonth(IssuedAt) + KeyParts.Padded14(Issuer) +
        Model + Series.PadLeft(3, '0') + Number.PadLeft(9, '0') + "1" + "11223344");

    public string Build()
    {
        var issuerTag = Issuer.Length == 11 ? "CPF" : "CNPJ";
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"<{Root} xmlns=\"{Namespace}\" versao=\"4.00\"><CTe><infCte Id=\"CTe{Key}\">");
        builder.Append(CultureInfo.InvariantCulture, $"<ide><mod>{Model}</mod><serie>{Series}</serie><nCT>{Number}</nCT><dhEmi>{IssuedAt}</dhEmi></ide>");
        builder.Append(CultureInfo.InvariantCulture, $"<emit><{issuerTag}>{Issuer}</{issuerTag}><xNome>Transportadora Exemplo</xNome><enderEmit><UF>{IssuerUf}</UF></enderEmit></emit>");

        if (Recipient is not null)
        {
            var tag = Recipient.Length == 11 ? "CPF" : "CNPJ";
            builder.Append(CultureInfo.InvariantCulture, $"<dest><{tag}>{Recipient}</{tag}><xNome>Destinatário Exemplo</xNome><enderDest><UF>{RecipientUf}</UF></enderDest></dest>");
        }

        builder.Append(CultureInfo.InvariantCulture, $"<vPrest><vTPrest>{Total}</vTPrest></vPrest></infCte></CTe></{Root}>");

        return builder.ToString();
    }
}

/// <summary>Uma NFS-e do padrão nacional de exemplo. A emissão da nota é <c>dhProc</c>; a da DPS é <c>dhEmi</c>.</summary>
public sealed record NfseSample
{
    public string Root { get; init; } = "NFSe";

    public string Namespace { get; init; } = "http://www.sped.fazenda.gov.br/nfse";

    public string Series { get; init; } = "1";

    public string Number { get; init; } = "123";

    public string ProcessedAt { get; init; } = "2026-05-11T02:10:00-03:00";

    public string DpsIssuedAt { get; init; } = "2026-05-10T23:50:00-03:00";

    public string Issuer { get; init; } = SampleData.IssuerCnpj;

    public string IssuerUf { get; init; } = "PE";

    public string? Taker { get; init; } = SampleData.PersonCpf;

    public string Total { get; init; } = "800.00";

    public string? AccessKey { get; init; }

    public string Key => AccessKey ?? CheckDigits.Mod11(
        "2611606" + "2" + (Issuer.Length == 11 ? "1" : "2") + KeyParts.Padded14(Issuer) +
        Number.PadLeft(13, '0') + KeyParts.YearMonth(ProcessedAt) + "000000001");

    public string Build()
    {
        var issuerTag = Issuer.Length == 11 ? "CPF" : "CNPJ";
        var builder = new StringBuilder();
        builder.Append(CultureInfo.InvariantCulture, $"<{Root} xmlns=\"{Namespace}\" versao=\"1.00\"><infNFSe Id=\"NFS{Key}\">");
        builder.Append(CultureInfo.InvariantCulture, $"<nNFSe>{Number}</nNFSe><dhProc>{ProcessedAt}</dhProc>");
        builder.Append(CultureInfo.InvariantCulture, $"<emit><{issuerTag}>{Issuer}</{issuerTag}><xNome>Prestador Exemplo</xNome><enderNac><UF>{IssuerUf}</UF></enderNac></emit>");
        builder.Append(CultureInfo.InvariantCulture, $"<DPS><infDPS><serie>{Series}</serie><dhEmi>{DpsIssuedAt}</dhEmi><tpEmit>1</tpEmit>");

        if (Taker is not null)
        {
            var tag = Taker.Length == 11 ? "CPF" : "CNPJ";
            builder.Append(CultureInfo.InvariantCulture, $"<toma><{tag}>{Taker}</{tag}><xNome>Tomador Exemplo</xNome></toma>");
        }

        builder.Append(CultureInfo.InvariantCulture, $"<valores><vServPrest><vServ>{Total}</vServ></vServPrest></valores></infDPS></DPS></infNFSe></{Root}>");

        return builder.ToString();
    }
}

public static class XmlMutations
{
    /// <summary>Troca um trecho do XML por outro e falha se o trecho não existe, para o caso de teste não ficar vazio.</summary>
    public static string Replace(string xml, string oldText, string newText) =>
        xml.Contains(oldText, StringComparison.Ordinal)
            ? xml.Replace(oldText, newText, StringComparison.Ordinal)
            : throw new InvalidOperationException($"O trecho '{oldText}' não existe no XML de exemplo.");
}
