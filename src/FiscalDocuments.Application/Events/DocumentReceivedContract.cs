using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Events;

/// <summary>Por que uma mensagem ficou fora do contrato. Cada motivo vira um código fixo, sem nome de campo nem valor.</summary>
public enum RejectReason
{
    InvalidJson,
    NotAnObject,
    BodyTooLarge,
    MissingField,
    ExtraField,
    DuplicateField,
    InvalidValue,
    UnknownType,
}

public static class RejectReasons
{
    public static string Code(RejectReason reason) => reason switch
    {
        RejectReason.InvalidJson => "json_invalido",
        RejectReason.NotAnObject => "nao_e_objeto",
        RejectReason.BodyTooLarge => "corpo_grande_demais",
        RejectReason.MissingField => "campo_ausente",
        RejectReason.ExtraField => "campo_a_mais",
        RejectReason.DuplicateField => "campo_repetido",
        RejectReason.InvalidValue => "valor_invalido",
        RejectReason.UnknownType => "tipo_desconhecido",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
    };
}

/// <summary>O evento lido, ou o motivo de a mensagem estar fora do contrato.</summary>
public sealed record ContractResult(DocumentReceivedEvent? Event, RejectReason? Reason)
{
    public static ContractResult Valid(DocumentReceivedEvent received) => new(received, null);

    public static ContractResult Rejected(RejectReason reason) => new(null, reason);
}

/// <summary>
/// O contrato do <c>DocumentReceived</c> (ADR 10): um objeto JSON com exatamente cinco campos. Um campo a mais é
/// rejeitado, porque é o caminho de um dado pessoal chegar à fila.
/// </summary>
public static partial class DocumentReceivedContract
{
    public const int MaxBodyBytes = 4096;

    private static readonly string[] Fields = ["documentId", "type", "issueDate", "issuerUf", "totalAmount"];
    private static readonly string[] Types = ["Nfe", "Cte", "Nfse"];

    [GeneratedRegex(@"^(0|[1-9][0-9]{0,14})(\.[0-9]{1,2})?$")]
    private static partial Regex AmountPattern();

    public static ContractResult Parse(byte[] body)
    {
        if (body.Length > MaxBodyBytes)
        {
            return ContractResult.Rejected(RejectReason.BodyTooLarge);
        }

        JsonDocument document;

        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException)
        {
            return ContractResult.Rejected(RejectReason.InvalidJson);
        }

        using (document)
        {
            return Read(document.RootElement);
        }
    }

    private static ContractResult Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return ContractResult.Rejected(RejectReason.NotAnObject);
        }

        var properties = root.EnumerateObject().ToList();
        var names = properties.Select(property => property.Name).ToList();

        if (names.Count != names.Distinct(StringComparer.Ordinal).Count())
        {
            return ContractResult.Rejected(RejectReason.DuplicateField);
        }

        if (names.Any(name => !Fields.Contains(name, StringComparer.Ordinal)))
        {
            return ContractResult.Rejected(RejectReason.ExtraField);
        }

        if (Fields.Any(field => !names.Contains(field, StringComparer.Ordinal)))
        {
            return ContractResult.Rejected(RejectReason.MissingField);
        }

        var values = properties.ToDictionary(property => property.Name, property => property.Value, StringComparer.Ordinal);
        var type = values["type"];

        if (type.ValueKind != JsonValueKind.String)
        {
            return ContractResult.Rejected(RejectReason.InvalidValue);
        }

        if (!Types.Contains(type.GetString(), StringComparer.Ordinal))
        {
            return ContractResult.Rejected(RejectReason.UnknownType);
        }

        if (!TryText(values["documentId"], out var id) || !Guid.TryParseExact(id, "D", out var documentId)
            || !TryText(values["issueDate"], out var date) || date.Length != 10
            || !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _)
            || !TryText(values["issuerUf"], out var uf) || !Uf.TryCreate(uf, allowForeign: false, out _)
            || !TryAmount(values["totalAmount"], out var amount))
        {
            return ContractResult.Rejected(RejectReason.InvalidValue);
        }

        return ContractResult.Valid(new DocumentReceivedEvent(documentId, type.GetString()!, date, uf, amount));
    }

    private static bool TryText(JsonElement element, out string text)
    {
        text = element.ValueKind == JsonValueKind.String ? element.GetString() ?? string.Empty : string.Empty;

        return element.ValueKind == JsonValueKind.String;
    }

    private static bool TryAmount(JsonElement element, out decimal amount)
    {
        amount = 0;

        return element.ValueKind == JsonValueKind.Number
            && AmountPattern().IsMatch(element.GetRawText())
            && decimal.TryParse(element.GetRawText(), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
    }
}
