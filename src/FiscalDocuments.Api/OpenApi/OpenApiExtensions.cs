using Scalar.AspNetCore;

namespace FiscalDocuments.Api.OpenApi;

public static class OpenApiExtensions
{
    public static IServiceCollection AddFiscalOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
            options.AddOperationTransformer<ETagHeaderTransformer>();
            options.AddOperationTransformer<UploadOperationTransformer>();
        });

        return services;
    }

    /// <summary>A descrição da API e a tela de navegação existem só em desenvolvimento, e são anônimas.</summary>
    public static WebApplication MapFiscalOpenApi(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            return app;
        }

        app.MapOpenApi().AllowAnonymous();
        app.MapScalarApiReference().AllowAnonymous();

        return app;
    }
}
