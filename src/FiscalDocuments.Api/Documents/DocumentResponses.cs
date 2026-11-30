using FiscalDocuments.Application.Documents.Ports;

namespace FiscalDocuments.Api.Documents;

/// <summary>O corpo do detalhe: o resumo da lista e a data de alteração. A versão vai só no <c>ETag</c>.</summary>
public sealed record DocumentBody(
    Guid Id,
    string Type,
    string AccessKey,
    string Number,
    string Series,
    DateTimeOffset IssuedAt,
    string IssueDate,
    string IssuerDocument,
    string IssuerUf,
    string? RecipientDocument,
    decimal TotalAmount,
    string Status,
    DateTimeOffset ReceivedAt,
    DateTimeOffset? UpdatedAt)
{
    public static DocumentBody From(DocumentDetail detail)
    {
        var s = detail.Summary;

        return new DocumentBody(
            s.Id, s.Type, s.AccessKey, s.Number, s.Series, s.IssuedAt, s.IssueDate, s.IssuerDocument,
            s.IssuerUf, s.RecipientDocument, s.TotalAmount, s.Status, s.ReceivedAt, detail.UpdatedAt);
    }

    public static string ETagOf(DocumentDetail detail) => $"\"{detail.Version}\"";
}
