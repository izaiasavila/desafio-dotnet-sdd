namespace FiscalDocuments.Api.Configuration;

/// <summary>Configuração do banco, lida de <c>ConnectionStrings:FiscalDocuments</c>.</summary>
public sealed class DatabaseSettings
{
    public const string Key = "ConnectionStrings:FiscalDocuments";

    public string? ConnectionString { get; set; }
}
