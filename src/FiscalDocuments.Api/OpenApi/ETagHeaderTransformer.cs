using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace FiscalDocuments.Api.OpenApi;

/// <summary>Marca um endpoint cuja resposta 200 traz a versão do documento no cabeçalho <c>ETag</c>.</summary>
public sealed class ReturnsETag
{
    public static ReturnsETag Instance { get; } = new();
}

/// <summary>Descreve o cabeçalho <c>ETag</c> na resposta 200 dos endpoints marcados com <see cref="ReturnsETag"/>.</summary>
internal sealed class ETagHeaderTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        var marked = context.Description.ActionDescriptor.EndpointMetadata.OfType<ReturnsETag>().Any();

        if (marked && operation.Responses is not null && operation.Responses.TryGetValue("200", out var response) && response is OpenApiResponse concrete)
        {
            concrete.Headers ??= new Dictionary<string, IOpenApiHeader>();
            concrete.Headers["ETag"] = new OpenApiHeader
            {
                Description = "A versão do documento, para usar no If-Match de uma alteração ou exclusão.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String },
            };
        }

        return Task.CompletedTask;
    }
}
