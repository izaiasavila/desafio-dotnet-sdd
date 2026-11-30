using FiscalDocuments.Api.Authentication;
using FiscalDocuments.Api.Endpoints;
using FiscalDocuments.Api.Errors;
using FiscalDocuments.Api.RateLimiting;
using FiscalDocuments.Application.Documents.GetDocument;
using FiscalDocuments.Application.Documents.GetDocumentXml;
using FiscalDocuments.Application.Documents.ListDocuments;
using FiscalDocuments.Application.Documents.ReceiveDocument;
using FiscalDocuments.Application.Results;
using MediatR;
using Microsoft.AspNetCore.Http.Features;

namespace FiscalDocuments.Api.Documents;

public sealed class DocumentEndpoints : IEndpointGroup
{
    public void Map(RouteGroupBuilder api)
    {
        var documents = api.MapGroup("/documents");

        documents.MapGet("/", ListAsync)
            .RequireScope(Scopes.Read);

        documents.MapGet("/{id:guid}", GetAsync)
            .RequireScope(Scopes.Read);

        documents.MapGet("/{id:guid}/xml", GetXmlAsync)
            .RequireScope(Scopes.Xml);

        documents.MapPost("/", ReceiveAsync)
            .DisableAntiforgery()
            .RequireScope(Scopes.Write)
            .RequireRateLimiting(UploadRateLimiting.PolicyName);
    }

    private static async Task<IResult> ListAsync(HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        string? Parameter(string name) => context.Request.Query.TryGetValue(name, out var values) && values.Count > 0 ? values.ToString() : null;

        var query = new ListDocumentsQuery(
            Parameter("page"),
            Parameter("pageSize"),
            Parameter("type"),
            Parameter("issuerUf"),
            Parameter("issueDateFrom"),
            Parameter("issueDateTo"),
            Parameter("issuer"),
            Parameter("recipient"),
            Parameter("accessKey"));

        var result = await sender.Send(query, cancellationToken);

        if (result.IsFailure)
        {
            return new ErrorResult(result.Error!);
        }

        context.Response.Headers.CacheControl = "private";

        return Results.Ok(result.Value);
    }

    private static async Task<IResult> GetAsync(Guid id, HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetDocumentQuery(id), cancellationToken);

        if (result.IsFailure)
        {
            return new ErrorResult(result.Error!);
        }

        context.Response.Headers.ETag = DocumentBody.ETagOf(result.Value);
        context.Response.Headers.CacheControl = "private";

        return Results.Ok(DocumentBody.From(result.Value));
    }

    private static async Task<IResult> GetXmlAsync(Guid id, HttpContext context, ISender sender, CancellationToken cancellationToken)
    {
        var subject = context.User.FindFirst("sub")?.Value;
        var result = await sender.Send(new GetDocumentXmlQuery(id, subject), cancellationToken);

        if (result.IsFailure)
        {
            return new ErrorResult(result.Error!);
        }

        // O XML inteiro, com o CPF: nenhum intermediário pode guardar esta resposta.
        context.Response.Headers.CacheControl = "no-store";

        return Results.File(result.Value, "application/xml", $"{id}.xml");
    }

    private static async Task<IResult> ReceiveAsync(HttpRequest request, ISender sender, CancellationToken cancellationToken)
    {
        if (!request.HasFormContentType)
        {
            return Fail(ErrorType.UnsupportedMediaType, "envio.nao_multipart", "O envio deve ser multipart/form-data.");
        }

        if (request.ContentLength > DocumentLimits.MaxBodyBytes)
        {
            return Fail(ErrorType.PayloadTooLarge, "envio.arquivo_grande_demais", "O arquivo passa de 1 MiB.");
        }

        // O corpo sem Content-Length (chunked) também para no limite, em vez de ir inteiro para o disco.
        var sizeLimit = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();

        if (sizeLimit is { IsReadOnly: false })
        {
            sizeLimit.MaxRequestBodySize = DocumentLimits.MaxBodyBytes;
        }

        IFormCollection form;

        try
        {
            form = await request.ReadFormAsync(new FormOptions { MultipartBodyLengthLimit = DocumentLimits.MaxBodyBytes }, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException)
        {
            return Fail(ErrorType.Validation, "envio.multipart_invalido", "O corpo multipart está quebrado ou passa do limite.");
        }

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

    /// <summary>O arquivo mais 64 KiB de cabeçalhos e delimitadores do multipart.</summary>
    public const long MaxBodyBytes = MaxFileBytes + 65_536;
}
