namespace FiscalDocuments.Domain.Documents;

/// <summary>
/// Um documento fiscal recebido. Os valores de busca (HMAC) chegam prontos, porque o Domain não conhece
/// a chave. Os dados fiscais não mudam depois de gravados (ADR 14).
/// </summary>
public sealed class Document
{
    private Document()
    {
    }

    public Guid Id { get; private init; }

    public DocumentType Type { get; private init; }

    public AccessKey AccessKey { get; private init; }

    public byte[] AccessKeyHash { get; private init; } = [];

    public string Number { get; private init; } = string.Empty;

    public string Series { get; private init; } = string.Empty;

    /// <summary>O instante da emissão, em UTC.</summary>
    public DateTimeOffset IssuedAt { get; private init; }

    /// <summary>A data local da emissão, como escrita no XML, sem conversão de fuso.</summary>
    public DateOnly IssueDate { get; private init; }

    public CpfCnpj Issuer { get; private init; }

    public byte[] IssuerHash { get; private init; } = [];

    public Uf IssuerUf { get; private init; }

    public CpfCnpj? Recipient { get; private init; }

    public byte[]? RecipientHash { get; private init; }

    public Money TotalAmount { get; private init; }

    public byte[] ContentSha256 { get; private init; } = [];

    public DocumentStatus Status { get; private init; }

    public DateTimeOffset ReceivedAt { get; private init; }

    /// <param name="issuedAt">A emissão com o fuso do XML. O dia local sai do relógio dela.</param>
    public static Document Receive(
        Guid id,
        AccessKey accessKey,
        byte[] accessKeyHash,
        string number,
        string series,
        DateTimeOffset issuedAt,
        CpfCnpj issuer,
        byte[] issuerHash,
        Uf issuerUf,
        CpfCnpj? recipient,
        byte[]? recipientHash,
        Money totalAmount,
        byte[] contentSha256,
        DateTimeOffset receivedAt)
    {
        return new Document
        {
            Id = id,
            Type = accessKey.Type,
            AccessKey = accessKey,
            AccessKeyHash = accessKeyHash,
            Number = number,
            Series = series,
            IssuedAt = issuedAt.ToUniversalTime(),
            IssueDate = DateOnly.FromDateTime(issuedAt.DateTime),
            Issuer = issuer,
            IssuerHash = issuerHash,
            IssuerUf = issuerUf,
            Recipient = recipient,
            RecipientHash = recipientHash,
            TotalAmount = totalAmount,
            ContentSha256 = contentSha256,
            Status = DocumentStatus.Received,
            ReceivedAt = receivedAt.ToUniversalTime(),
        };
    }
}
