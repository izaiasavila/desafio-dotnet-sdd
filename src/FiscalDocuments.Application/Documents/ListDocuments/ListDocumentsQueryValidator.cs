using System.Globalization;
using FiscalDocuments.Domain.Documents;

namespace FiscalDocuments.Application.Documents.ListDocuments;

/// <summary>
/// Valida os parâmetros da lista. Cada erro leva o nome do parâmetro e a regra, nunca o valor recebido
/// (arquitetura: Erros, e FR-006).
/// </summary>
public static class ListDocumentsQueryValidator
{
    public const int DefaultPage = 1;
    public const int MaxPage = 1_000_000;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static (ListDocumentsFilters? Filters, IReadOnlyDictionary<string, string[]> Errors) Validate(ListDocumentsQuery query)
    {
        var errors = new Dictionary<string, string[]>();

        var page = Number(query.Page, DefaultPage, MaxPage, "page", "inteiro de 1 a 1000000", errors);
        var pageSize = Number(query.PageSize, DefaultPageSize, MaxPageSize, "pageSize", "inteiro de 1 a 100", errors);
        var type = OptionalType(query.Type, errors);
        var uf = OptionalUf(query.IssuerUf, errors);
        var from = OptionalDate(query.IssueDateFrom, "issueDateFrom", errors);
        var to = OptionalDate(query.IssueDateTo, "issueDateTo", errors);
        var issuer = OptionalParty(query.Issuer, "issuer", errors);
        var recipient = OptionalParty(query.Recipient, "recipient", errors);
        var key = OptionalKey(query.AccessKey, errors);

        if (from is not null && to is not null && from > to && !errors.ContainsKey("issueDateFrom") && !errors.ContainsKey("issueDateTo"))
        {
            errors["issueDateFrom"] = ["O período está invertido: a data inicial passa da final."];
        }

        return errors.Count > 0
            ? (null, errors)
            : (new ListDocumentsFilters(page, pageSize, type, uf, from, to, issuer, recipient, key), errors);
    }

    private static int Number(string? raw, int fallback, int max, string name, string rule, Dictionary<string, string[]> errors)
    {
        if (raw is null)
        {
            return fallback;
        }

        if (int.TryParse(raw, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value >= 1 && value <= max)
        {
            return value;
        }

        errors[name] = [$"Parâmetro {name} fora do formato ({rule})."];

        return fallback;
    }

    private static DocumentType? OptionalType(string? raw, Dictionary<string, string[]> errors)
    {
        if (raw is null)
        {
            return null;
        }

        if (Enum.TryParse<DocumentType>(raw, ignoreCase: false, out var type) && Enum.IsDefined(type) && !int.TryParse(raw, out _))
        {
            return type;
        }

        errors["type"] = ["Parâmetro type fora do formato (Nfe, Cte ou Nfse)."];

        return null;
    }

    private static string? OptionalUf(string? raw, Dictionary<string, string[]> errors)
    {
        if (raw is null)
        {
            return null;
        }

        if (Uf.TryCreate(raw, allowForeign: false, out var uf))
        {
            return uf.Value;
        }

        errors["issuerUf"] = ["Parâmetro issuerUf fora do formato (uma das 27 UFs)."];

        return null;
    }

    private static DateOnly? OptionalDate(string? raw, string name, Dictionary<string, string[]> errors)
    {
        if (raw is null)
        {
            return null;
        }

        if (raw.Length == 10 && DateOnly.TryParseExact(raw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        errors[name] = [$"Parâmetro {name} fora do formato (AAAA-MM-DD)."];

        return null;
    }

    private static CpfCnpj? OptionalParty(string? raw, string name, Dictionary<string, string[]> errors)
    {
        if (raw is null)
        {
            return null;
        }

        if (CpfCnpj.TryCreate(raw, out var party))
        {
            return party;
        }

        errors[name] = [$"Parâmetro {name} fora do formato (CPF ou CNPJ completo)."];

        return null;
    }

    private static string? OptionalKey(string? raw, Dictionary<string, string[]> errors)
    {
        if (raw is null)
        {
            return null;
        }

        if (AccessKey.IsValidFormat(raw))
        {
            return raw;
        }

        errors["accessKey"] = ["Parâmetro accessKey fora do formato (chave de 44 ou 50 posições, sem prefixo)."];

        return null;
    }
}
