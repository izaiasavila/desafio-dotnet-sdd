namespace FiscalDocuments.Api.Configuration;

/// <summary>Configuração do token, lida de <c>Authentication:Schemes:Bearer</c>.</summary>
public sealed class BearerSettings
{
    public const string Section = "Authentication:Schemes:Bearer";

    public string? ValidIssuer { get; set; }

    public string[] ValidAudiences { get; set; } = [];

    public string? Authority { get; set; }
}
