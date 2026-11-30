namespace FiscalDocuments.Api.Authentication;

/// <summary>Os quatro escopos do sistema (ADR 13). O nome do escopo é também o nome da política.</summary>
public static class Scopes
{
    public const string Read = "documents:read";
    public const string Write = "documents:write";
    public const string Delete = "documents:delete";
    public const string Xml = "documents:xml";

    public static IReadOnlyList<string> All { get; } = [Read, Write, Delete, Xml];
}
