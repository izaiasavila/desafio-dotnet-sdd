using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Documents.Ports;

/// <summary>Lê e valida o XML de um dos três leiautes (docs/arquitetura.md, "Regras fiscais").</summary>
public interface IFiscalXmlReader
{
    XmlReadResult Read(byte[] content);
}

/// <summary>Os dados que o sistema extrai do XML, já validados e nos tipos do Domain.</summary>
public sealed record ParsedDocument(
    AccessKey AccessKey,
    string Number,
    string Series,
    DateTimeOffset IssuedAt,
    CpfCnpj Issuer,
    Uf IssuerUf,
    CpfCnpj? Recipient,
    Money TotalAmount)
{
    public DocumentType Type => AccessKey.Type;
}

/// <summary>O problema encontrado. A mensagem cita o caminho do campo, nunca o valor.</summary>
public sealed record XmlReadError(string Code, string Message);

public sealed record XmlReadResult
{
    private XmlReadResult()
    {
    }

    public ParsedDocument? Document { get; private init; }

    public XmlReadError? Error { get; private init; }

    public static XmlReadResult Success(ParsedDocument document) => new() { Document = document };

    public static XmlReadResult Failure(string code, string message) => new() { Error = new XmlReadError(code, message) };
}
