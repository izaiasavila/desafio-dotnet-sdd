using Microsoft.Extensions.Options;

namespace FiscalDocuments.Api.Configuration;

public sealed class RateLimitSettingsValidator : IValidateOptions<RateLimitSettings>
{
    public ValidateOptionsResult Validate(string? name, RateLimitSettings options)
    {
        return options.UploadsPerMinute switch
        {
            null => ValidateOptionsResult.Fail($"Configuração inválida: {RateLimitSettings.UploadsKey}: ausente"),
            <= 0 => ValidateOptionsResult.Fail($"Configuração inválida: {RateLimitSettings.UploadsKey}: deve ser maior que zero"),
            _ => ValidateOptionsResult.Success,
        };
    }
}
