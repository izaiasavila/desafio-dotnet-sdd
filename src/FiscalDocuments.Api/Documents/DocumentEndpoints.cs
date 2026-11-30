using FiscalDocuments.Api.Authentication;
using FiscalDocuments.Api.Endpoints;
using FiscalDocuments.Api.Errors;
using FiscalDocuments.Application.Documents.ReceiveDocument;
using FiscalDocuments.Application.Results;
using MediatR;

namespace FiscalDocuments.Api.Documents;

public sealed class DocumentEndpoints : IEndpointGroup
{
    public void Map(RouteGroupBuilder api)
    {
        var documents = api.MapGroup("/documents");

        documents.MapPost("/", ReceiveAsync)
            .DisableAntiforgery()
            .RequireScope(Scopes.Write);
    }

    private static async Task<IResult> ReceiveAsync(HttpRequest request, ISender sender, CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
        {
            return Fail(ErrorType.UnsupportedMediaType, "envio.nao_multipart", "O envio deve ser multipart/form-data.");
        }

        var form = await request.ReadFormAsync(cancellationToken);
        var files = form.Files.Where(file => file.Name == "file").ToList();

        if (files.Count == 0)
        {
            return Fail(ErrorType.Validation, "envio.arquivo_ausente", "O campo file não foi enviado.");
        }

        if (files.Count > 1)
        {
            return Fail(ErrorType.Validation, "envio.mais_de_um_arquivo", "Envie um só arquivo no campo file.");
        }

        var file = files[0];

        if (file.Length == 0)
        {
            return Fail(ErrorType.Validation, "envio.arquivo_vazio", "O arquivo enviado está vazio.");
        }

        if (file.Length > DocumentLimits.MaxFileBytes)
        {
            return Fail(ErrorType.PayloadTooLarge, "envio.arquivo_grande_demais", "O arquivo passa de 1 MiB.");
        }

        await using var stream = file.OpenReadStream();
        using var buffer = new MemoryStream((int)file.Length);
        await stream.CopyToAsync(buffer, cancellationToken);

        var result = await sender.Send(new ReceiveDocumentCommand(buffer.ToArray()), cancellationToken);

        if (result.IsFailure)
        {
            return new ErrorResult(result.Error!);
        }

        var value = result.Value;
        var body = new { id = value.Id, type = value.Type, accessKey = value.AccessKey, created = value.Created };

        return value.Created
            ? Results.Created($"/api/documents/{value.Id}", body)
            : Results.Ok(body);
    }

    private static ErrorResult Fail(ErrorType type, string code, string message) => new(new Error(type, code, message));
}

public static class DocumentLimits
{
    public const long MaxFileBytes = 1_048_576;
}
