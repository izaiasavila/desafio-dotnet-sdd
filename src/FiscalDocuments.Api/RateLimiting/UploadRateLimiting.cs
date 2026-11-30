using System.Globalization;
using System.Threading.RateLimiting;
using FiscalDocuments.Api.Configuration;
using FiscalDocuments.Api.Errors;
using FiscalDocuments.Application.Results;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace FiscalDocuments.Api.RateLimiting;

/// <summary>A janela do limite. O padrão é um minuto, e só os testes a alteram.</summary>
public sealed class UploadRateLimitOptions
{
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(1);
}

/// <summary>
/// Limite de envios por cliente: janela fixa por instância, particionada pela claim <c>sub</c>. Um token sem
/// <c>sub</c> cai numa partição única compartilhada. Sem fila: quem passa do limite recebe 429 na hora.
/// </summary>
public static class UploadRateLimiting
{
    public const string PolicyName = "uploads";

    private const string AnonymousPartition = "<sem-sub>";

    public static IServiceCollection AddUploadRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitSettings>().BindConfiguration(RateLimitSettings.Section);
        services.AddSingleton<IValidateOptions<RateLimitSettings>, RateLimitSettingsValidator>();
        services.AddOptions<UploadRateLimitOptions>();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = RejectAsync;
            options.AddPolicy(PolicyName, context =>
            {
                var limit = context.RequestServices.GetRequiredService<IOptions<RateLimitSettings>>().Value.UploadsPerMinute!.Value;
                var window = context.RequestServices.GetRequiredService<IOptions<UploadRateLimitOptions>>().Value.Window;
                var subject = context.User.FindFirst("sub")?.Value ?? AnonymousPartition;

                return RateLimitPartition.GetFixedWindowLimiter(subject, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = limit,
                    Window = window,
                    QueueLimit = 0,
                    AutoReplenishment = true,
                });
            });
        });

        return services;
    }

    private static async ValueTask RejectAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var seconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
            ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
            : 60;

        context.HttpContext.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);

        await new ErrorResult(new Error(ErrorType.TooManyRequests, "envio.limite_excedido", "Limite de envios por minuto excedido."))
            .ExecuteAsync(context.HttpContext);
    }
}
