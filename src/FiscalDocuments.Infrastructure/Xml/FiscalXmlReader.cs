using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Infrastructure.Xml;

/// <summary>
/// Lê os três leiautes pelos caminhos de docs/arquitetura.md, seção "Regras fiscais". Lê sem DTD e sem
/// resolver nada externo. As mensagens citam o caminho do campo e a regra, nunca o valor.
/// </summary>
public sealed partial class FiscalXmlReader : IFiscalXmlReader
{
    private const string NfeNamespace = "http://www.portalfiscal.inf.br/nfe";
    private const string CteNamespace = "http://www.portalfiscal.inf.br/cte";
    private const string NfseNamespace = "http://www.sped.fazenda.gov.br/nfse";

    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}T[0-9]{2}:[0-9]{2}:[0-9]{2}[+-][0-9]{2}:00$")]
    private static partial Regex DateTimePattern();

    [GeneratedRegex("^(0|[1-9][0-9]{0,2})$")]
    private static partial Regex SeriesPattern();

    [GeneratedRegex("^[0-9]{1,5}$")]
    private static partial Regex NfseSeriesPattern();

    [GeneratedRegex("^[1-9][0-9]{0,8}$")]
    private static partial Regex NumberPattern();

    [GeneratedRegex("^[1-9][0-9]{0,12}$")]
    private static partial Regex NfseNumberPattern();

    public XmlReadResult Read(byte[] content)
    {
        XDocument document;

        try
        {
            if (HasDoctype(content))
            {
                return XmlReadResult.Failure("xml.dtd_proibido", "O XML não pode ter DTD nem entidade externa.");
            }

            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                CloseInput = true,
            };

            using var reader = XmlReader.Create(new MemoryStream(content), settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            return XmlReadResult.Failure("xml.malformado", "O arquivo não é um XML bem formado.");
        }

        var root = document.Root!;

        try
        {
            return (root.Name.LocalName, root.Name.NamespaceName) switch
            {
                ("nfeProc", NfeNamespace) => XmlReadResult.Success(ReadNfe(root)),
                ("cteProc", CteNamespace) => XmlReadResult.Success(ReadCte(root)),
                ("NFSe", NfseNamespace) => XmlReadResult.Success(ReadNfse(root)),
                _ => XmlReadResult.Failure("xml.raiz_desconhecida", "A raiz ou o namespace do XML não é de um leiaute aceito."),
            };
        }
        catch (FieldException problem)
        {
            return XmlReadResult.Failure(problem.Code, problem.Message);
        }
    }

    /// <summary>
    /// Varre só o prólogo, até o primeiro elemento. O DOCTYPE vem antes da raiz, então a varredura para
    /// nele, sem resolver recurso externo e sem expandir nenhuma entidade.
    /// </summary>
    private static bool HasDoctype(byte[] content)
    {
        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Parse,
            XmlResolver = null,
            MaxCharactersFromEntities = 1024,
            CloseInput = true,
        };

        using var reader = XmlReader.Create(new MemoryStream(content), settings);

        while (reader.Read())
        {
            if (reader.NodeType == XmlNodeType.DocumentType)
            {
                return true;
            }

            if (reader.NodeType == XmlNodeType.Element)
            {
                return false;
            }
        }

        return false;
    }

    private static ParsedDocument ReadNfe(XElement root)
    {
        var info = Descend(root, "NFe", "NFe/infNFe", "infNFe");
        const string basePath = "NFe/infNFe";

        RequireModel(info, basePath, "55");
        var series = Text(info, basePath, "ide", "serie");
        Check(SeriesPattern().IsMatch(series), $"{basePath}/ide/serie", "0 a 999, sem zero à esquerda");
        var number = Text(info, basePath, "ide", "nNF");
        Check(NumberPattern().IsMatch(number), $"{basePath}/ide/nNF", "até 9 dígitos, sem zero à esquerda");
        var issuedAt = DateTimeField(Text(info, basePath, "ide", "dhEmi"), $"{basePath}/ide/dhEmi");
        var issuer = Party(Child(info, basePath, "emit"), $"{basePath}/emit", required: true)!.Value;
        var uf = IssuerUf(info, basePath, "emit", "enderEmit");

        var recipient = Recipient(info.Element(info.Name.Namespace + "dest"), $"{basePath}/dest");
        var total = MoneyField(Text(info, basePath, "total", "ICMSTot", "vNF"), $"{basePath}/total/ICMSTot/vNF", 13);
        var key = Key(info, basePath, "NFe", DocumentType.Nfe, issuer);

        return new ParsedDocument(key, number, series, issuedAt, issuer, uf, recipient, total);
    }

    private static ParsedDocument ReadCte(XElement root)
    {
        var info = Descend(root, "CTe", "CTe/infCte", "infCte");
        const string basePath = "CTe/infCte";

        RequireModel(info, basePath, "57");
        var series = Text(info, basePath, "ide", "serie");
        Check(SeriesPattern().IsMatch(series), $"{basePath}/ide/serie", "0 a 999, sem zero à esquerda");
        var number = Text(info, basePath, "ide", "nCT");
        Check(NumberPattern().IsMatch(number), $"{basePath}/ide/nCT", "até 9 dígitos, sem zero à esquerda");
        var issuedAt = DateTimeField(Text(info, basePath, "ide", "dhEmi"), $"{basePath}/ide/dhEmi");
        var issuer = Party(Child(info, basePath, "emit"), $"{basePath}/emit", required: true)!.Value;
        var uf = IssuerUf(info, basePath, "emit", "enderEmit");

        var recipient = Recipient(info.Element(info.Name.Namespace + "dest"), $"{basePath}/dest");
        var total = MoneyField(Text(info, basePath, "vPrest", "vTPrest"), $"{basePath}/vPrest/vTPrest", 13);
        var key = Key(info, basePath, "CTe", DocumentType.Cte, issuer);

        return new ParsedDocument(key, number, series, issuedAt, issuer, uf, recipient, total);
    }

    private static ParsedDocument ReadNfse(XElement root)
    {
        var info = Child(root, "NFSe", "infNFSe");
        const string basePath = "infNFSe";
        var dps = Child(Child(info, basePath, "DPS"), $"{basePath}/DPS", "infDPS");
        const string dpsPath = "infNFSe/DPS/infDPS";

        var series = Text(dps, dpsPath, "serie");
        Check(NfseSeriesPattern().IsMatch(series), $"{dpsPath}/serie", "até 5 dígitos");
        var number = Text(info, basePath, "nNFSe");
        Check(NfseNumberPattern().IsMatch(number), $"{basePath}/nNFSe", "até 13 dígitos, sem zero à esquerda");
        var issuedAt = DateTimeField(Text(info, basePath, "dhProc"), $"{basePath}/dhProc");
        var issuer = Party(Child(info, basePath, "emit"), $"{basePath}/emit", required: true)!.Value;
        var uf = IssuerUf(info, basePath, "emit", "enderNac");

        var taker = dps.Element(dps.Name.Namespace + "toma");
        var recipient = taker is null ? null : Party(taker, $"{dpsPath}/toma", required: false);
        var total = MoneyField(Text(dps, dpsPath, "valores", "vServPrest", "vServ"), $"{dpsPath}/valores/vServPrest/vServ", 15);
        var key = Key(info, basePath, "NFS", DocumentType.Nfse, issuer);

        return new ParsedDocument(key, number, series, issuedAt, issuer, uf, recipient, total);
    }

    private static XElement Descend(XElement root, string first, string path, string second)
    {
        var level = Child(root, string.Empty, first, first);

        return Child(level, first, second, path);
    }

    private static XElement Child(XElement parent, string parentPath, string name, string? fullPath = null)
    {
        return parent.Element(parent.Name.Namespace + name)
            ?? throw new FieldException("xml.campo_ausente", $"Campo {fullPath ?? $"{parentPath}/{name}"} ausente.");
    }

    private static string Text(XElement parent, string parentPath, params string[] names)
    {
        var current = parent;
        var path = parentPath;

        foreach (var name in names)
        {
            path += "/" + name;
            current = current.Element(current.Name.Namespace + name)
                ?? throw new FieldException("xml.campo_ausente", $"Campo {path} ausente.");
        }

        return current.Value;
    }

    private static void RequireModel(XElement info, string basePath, string expected)
    {
        var model = Text(info, basePath, "ide", "mod");

        if (model != expected)
        {
            throw new FieldException("xml.modelo_nao_aceito", $"Campo {basePath}/ide/mod não aceito: só o modelo {expected} é aceito.");
        }
    }

    private static void Check(bool valid, string path, string rule)
    {
        if (!valid)
        {
            throw new FieldException("xml.campo_invalido", $"Campo {path} fora do formato ({rule}).");
        }
    }

    private static DateTimeOffset DateTimeField(string text, string path)
    {
        var valid = DateTimePattern().IsMatch(text)
            && DateTimeOffset.TryParseExact(text, "yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture, DateTimeStyles.None, out var value);

        Check(valid, path, "data e hora com fuso");

        return DateTimeOffset.ParseExact(text, "yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
    }

    private static Money MoneyField(string text, string path, int maxIntegerDigits)
    {
        Check(Money.TryCreate(text, maxIntegerDigits, out var money), path, $"valor com até {maxIntegerDigits} inteiros e 2 decimais");

        return money;
    }

    private static Uf IssuerUf(XElement info, string basePath, string partyName, string addressName)
    {
        var text = Text(info, basePath, partyName, addressName, "UF");
        Check(Uf.TryCreate(text, allowForeign: false, out var uf), $"{basePath}/{partyName}/{addressName}/UF", "uma das 27 UFs");

        return uf;
    }

    /// <summary>CPF ou CNPJ do participante. Devolve <c>null</c> quando o participante não tem documento brasileiro.</summary>
    private static CpfCnpj? Party(XElement party, string path, bool required)
    {
        var ns = party.Name.Namespace;
        var cnpj = party.Element(ns + "CNPJ");
        var cpf = party.Element(ns + "CPF");

        if (cnpj is null && cpf is null)
        {
            return required
                ? throw new FieldException("xml.campo_ausente", $"Campo {path}/CNPJ ou {path}/CPF ausente.")
                : null;
        }

        var (element, tag) = cnpj is not null ? (cnpj, "CNPJ") : (cpf!, "CPF");
        var fieldPath = $"{path}/{tag}";
        var raw = element.Value;
        var valid = CpfCnpj.TryCreate(raw, out var document) && document.Value == raw && document.IsCpf == (tag == "CPF");

        Check(valid, fieldPath, tag == "CPF" ? "11 dígitos" : "12 letras maiúsculas ou dígitos e 2 dígitos");

        return document;
    }

    private static CpfCnpj? Recipient(XElement? party, string path)
    {
        if (party is null)
        {
            return null;
        }

        var cnpj = party.Element(party.Name.Namespace + "CNPJ");

        // CT-e: CNPJ só com zeros identifica participante estrangeiro, que fica sem documento.
        if (cnpj is not null && cnpj.Value.All(c => c == '0') && cnpj.Value.Length == 14)
        {
            return null;
        }

        return Party(party, path, required: false);
    }

    private static AccessKey Key(XElement info, string basePath, string prefix, DocumentType type, CpfCnpj issuer)
    {
        var id = info.Attribute("Id")?.Value
            ?? throw new FieldException("xml.campo_ausente", $"Campo {basePath}/@Id ausente.");
        var path = $"{basePath}/@Id";

        Check(id.StartsWith(prefix, StringComparison.Ordinal), path, $"prefixo {prefix} e a chave de acesso");
        Check(AccessKey.TryCreate(type, id[prefix.Length..], issuer.IsCpf, out var key), path, $"prefixo {prefix} e a chave de acesso");

        return key;
    }

    private sealed class FieldException(string code, string message) : Exception(message)
    {
        public string Code { get; } = code;
    }
}
