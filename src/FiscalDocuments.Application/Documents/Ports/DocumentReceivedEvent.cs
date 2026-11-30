using System.Globalization;
using System.Text.Json;
using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Documents.Ports;

/// <summary>
/// O corpo do evento <c>DocumentReceived</c>: os cinco campos que o resumo usa e nenhum outro. Não leva
/// CPF, CNPJ, chave de acesso, nome nem endereço (ADR 10).
/// </summary>
public sealed record DocumentReceivedEvent(Guid DocumentId, string Type, string IssueDate, string IssuerUf, decimal TotalAmount)
{
    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web);

    public static DocumentReceivedEvent From(Document document) => new(
        document.Id,
        document.Type.ToString(),
        document.IssueDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        document.IssuerUf.Value,
        document.TotalAmount.Value);
}
