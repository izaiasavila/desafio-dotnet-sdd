using Microsoft.Extensions.Options;

namespace FiscalDocuments.Api.Configuration;

/// <summary>
/// Confere emissor e audiência sempre, e a autoridade fora do ambiente de desenvolvimento.
/// A mensagem de cada falha cita a chave e a regra, nunca o valor.
/// </summary>
public sealed class BearerSettingsValidator(IHostEnvironment environment) : IValidateOptions<BearerSettings>
{
    public ValidateOptionsResult Validate(string? name, BearerSettings options)
    {
        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ValidIssuer))
        {
            failures.Add(Failure("ValidIssuer", "ausente"));
        }

        if (options.ValidAudiences.Length == 0 || options.ValidAudiences.Any(string.IsNullOrWhiteSpace))
        {
            failures.Add(Failure("ValidAudiences", "pelo menos uma audiência, nenhuma vazia"));
        }

        if (!environment.IsDevelopment())
        {
            if (string.IsNullOrWhiteSpace(options.Authority))
            {
                failures.Add(Failure("Authority", "obrigatória fora do ambiente de desenvolvimento"));
            }
            else if (!IsAbsoluteHttps(options.Authority))
            {
                failures.Add(Failure("Authority", "deve ser uma URL https absoluta"));
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static string Failure(string key, string rule) =>
        $"Configuração inválida: {BearerSettings.Section}:{key}: {rule}";

    private static bool IsAbsoluteHttps(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps;
}
