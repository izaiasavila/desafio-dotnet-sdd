namespace FiscalDocuments.Api.Configuration;

/// <summary>Limite de envios por cliente, lido de <c>RateLimiting:UploadsPerMinute</c>.</summary>
public sealed class RateLimitSettings
{
    public const string Section = "RateLimiting";

    public const string UploadsKey = "RateLimiting:UploadsPerMinute";

    public int? UploadsPerMinute { get; set; }
}
