using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace FiscalDocuments.Api.OpenApi;

/// <summary>Marca o endpoint de envio de arquivo, cujo corpo o código lê direto da requisição.</summary>
public sealed class UploadsMultipartFile
{
    public static UploadsMultipartFile Instance { get; } = new();
}

/// <summary>
/// Descreve o corpo <c>multipart/form-data</c> com o campo <c>file</c> e os cabeçalhos <c>Location</c> (201) e
/// <c>Retry-After</c> (429). O ASP.NET não enxerga o arquivo, porque o endpoint lê o formulário por conta própria.
/// </summary>
internal sealed class UploadOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (!context.Description.ActionDescriptor.EndpointMetadata.OfType<UploadsMultipartFile>().Any())
        {
            return Task.CompletedTask;
        }

        operation.RequestBody = new OpenApiRequestBody
        {
            Required = true,
            Description = "O XML da NF-e, do CT-e ou da NFS-e, de até 1 MiB, no campo file.",
            Content = new Dictionary<string, OpenApiMediaType>
            {
                ["multipart/form-data"] = new OpenApiMediaType
                {
                    Schema = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Required = new HashSet<string> { "file" },
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["file"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" },
                        },
                    },
                },
            },
        };

        AddHeader(operation, "201", "Location", "O endereço do documento criado.", JsonSchemaType.String);
        AddHeader(operation, "429", "Retry-After", "Os segundos até o cliente poder enviar de novo.", JsonSchemaType.Integer);

        return Task.CompletedTask;
    }

    private static void AddHeader(OpenApiOperation operation, string status, string name, string description, JsonSchemaType type)
    {
        if (operation.Responses is not null && operation.Responses.TryGetValue(status, out var response) && response is OpenApiResponse concrete)
        {
            concrete.Headers ??= new Dictionary<string, IOpenApiHeader>();
            concrete.Headers[name] = new OpenApiHeader { Description = description, Schema = new OpenApiSchema { Type = type } };
        }
    }
}
