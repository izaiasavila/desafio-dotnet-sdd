using System.Text.Json;
using FiscalDocuments.Api.Authentication;
using FiscalDocuments.Api.Endpoints;
using FiscalDocuments.Api.Errors;
using FiscalDocuments.Api.OpenApi;
using FiscalDocuments.Api.RateLimiting;
using FiscalDocuments.Application.Documents.DeleteDocument;
using FiscalDocuments.Application.Documents.GetDocument;
using FiscalDocuments.Application.Documents.GetDocumentXml;
using FiscalDocuments.Application.Documents.ListDocuments;
using FiscalDocuments.Application.Documents.Ports;
using FiscalDocuments.Application.Documents.ReceiveDocument;
using FiscalDocuments.Application.Documents.ReviewDocument;
using FiscalDocuments.Application.Results;
using FiscalDocuments.Domain.Documents;
using MediatR;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace FiscalDocuments.Api.Documents;

public sealed class DocumentEndpoints : IEndpointGroup
{
    private static readonly string[] ListParameters =
        ["page", "pageSize", "type", "issuerUf", "issueDateFrom", "issueDateTo", "issuer", "recipient", "accessKey"];

    public void Map(RouteGroupBuilder api)
    {
        var documents = api.MapGroup("/documents");

        documents.MapGet("/", ListAsync)
            .RequireScope(Scopes.Read)
            .AddEndpointFilter(new QueryParameterFilter(ListParameters))
            .WithSummary("Lista os documentos, paginados e com filtros")
            .Produces<DocumentPage>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        documents.MapGet("/{id:guid}", GetAsync)
            .RequireScope(Scopes.Read)
            .WithSummary("Mostra um documento, com a versão no ETag")
            .WithMetadata(ReturnsETag.Instance)
            .Produces<DocumentBody>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status410Gone);

        documents.MapGet("/{id:guid}/xml", GetXmlAsync)
            .RequireScope(Scopes.Xml)
            .WithSummary("Baixa o XML original, decifrado")
            .Produces(StatusCodes.Status200OK, contentType: "application/xml")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status410Gone)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        documents.MapPatch("/{id:guid}", ReviewAsync)
            .RequireScope(Scopes.Write)
            .WithSummary("Marca o documento como revisado, com If-Match obrigatório")
            .WithMetadata(ReturnsETag.Instance)
            .Produces<DocumentBody>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status410Gone)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

        documents.MapDelete("/{id:guid}", DeleteAsync)
            .RequireScope(Scopes.Delete)
            .WithSummary("Exclui o documento sem apagar o registro, com If-Match opcional")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed);

        documents.MapPost("/", ReceiveAsync)
            .DisableAntiforgery()
            .RequireScope(Scopes.Write)
            .RequireRateLimiting(UploadRateLimiting.PolicyName)
            .WithSummary("Recebe o XML de um documento fiscal")
            .WithMetadata(UploadsMultipartFile.Instance)
            .Produces<ReceiveDocumentBody>(StatusCodes.Status201Created)
            .Produces<ReceiveDocumentBody>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static async Task<IResult> ListAsync(
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken,
        [FromQuery] string? page = null,
        [FromQuery] string? pageSize = null,
        [FromQuery] string? type = null,
        [FromQuery] string? issuerUf = null,
        [FromQuery] string? issueDateFrom = null,
        [FromQuery] string? issueDateTo = null,
        [FromQuery] string? issuer = null,
        [FromQuery] string? recipient = null,
        [FromQuery] string? accessKey = null)
    {
        var query = new ListDocumentsQuery(page, pageSize, type, issuerUf, issueDateFrom, issueDateTo, issuer, recipient, accessKey);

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

    private static async Task<IResult> DeleteAsync(Guid id, HttpContext context, ISender sender, CancellationToken cancellationToken, [FromHeader(Name = "If-Match")] string? ifMatch = null)
    {
        var result = await sender.Send(new DeleteDocumentCommand(id, IfMatchVersion(ifMatch), context.User.FindFirst("sub")?.Value), cancellationToken);

        return result.IsFailure ? new ErrorResult(result.Error!) : Results.NoContent();
    }

    private static async Task<IResult> ReviewAsync(Guid id, HttpContext context, ISender sender, CancellationToken cancellationToken, [FromHeader(Name = "If-Match")] string? ifMatch = null)
    {
        var status = await ReadStatusAsync(context.Request, cancellationToken);

        if (status is null)
        {
            return Fail(ErrorType.Validation, "documento.corpo_invalido", "O corpo deve ser um objeto JSON só com o campo status (Received ou Reviewed).");
        }

        var command = new ReviewDocumentCommand(id, status.Value, IfMatchVersion(ifMatch), context.User.FindFirst("sub")?.Value);
        var result = await sender.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            return new ErrorResult(result.Error!);
        }

        context.Response.Headers.ETag = DocumentBody.ETagOf(result.Value);

        return Results.Ok(DocumentBody.From(result.Value));
    }

    /// <summary>Lê só <c>{"status": "..."}</c>. Qualquer outra coisa (campo a mais, repetido, tipo errado, JSON quebrado) é <c>null</c>.</summary>
    private static async Task<DocumentStatus?> ReadStatusAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var sizeLimit = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();

        if (sizeLimit is { IsReadOnly: false })
        {
            sizeLimit.MaxRequestBodySize = 4096;
        }

        try
        {
            using var body = await JsonDocument.ParseAsync(request.Body, cancellationToken: cancellationToken);
            var root = body.RootElement;

            if (root.ValueKind != JsonValueKind.Object || root.EnumerateObject().Count() != 1)
            {
                return null;
            }

            var property = root.EnumerateObject().Single();

            return property is { Name: "status", Value.ValueKind: JsonValueKind.String }
                && Enum.TryParse<DocumentStatus>(property.Value.GetString(), ignoreCase: false, out var status)
                && Enum.IsDefined(status)
                && !int.TryParse(property.Value.GetString(), out _)
                    ? status
                    : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// A versão do <c>If-Match</c>: <c>null</c> se o cabeçalho não veio, os dígitos se veio como o <c>ETag</c>
    /// forte da API, e vazio para qualquer outra forma (<c>*</c>, valor fraco, lista, texto), que nunca é a versão atual.
    /// </summary>
    internal static string? IfMatchVersion(string? raw)
    {
        if (raw is null)
        {
            return null;
        }

        return raw.Length >= 3 && raw[0] == '"' && raw[^1] == '"' && raw[1..^1].All(char.IsAsciiDigit)
            ? raw[1..^1]
            : string.Empty;
    }

    private static async Task<IResult> ReceiveAsync(HttpRequest request, ISender sender, CancellationToken cancellationToken)
    {
        // Só multipart/form-data: HasFormContentType também aceita application/x-www-form-urlencoded (ADR 16, 002/FR-018).
        if (!IsMultipartFormData(request.ContentType))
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
        var body = new ReceiveDocumentBody(value.Id, value.Type, value.AccessKey, value.Created);

        return value.Created
            ? Results.Created($"/api/documents/{value.Id}", body)
            : Results.Ok(body);
    }

    private static bool IsMultipartFormData(string? contentType) =>
        MediaTypeHeaderValue.TryParse(contentType, out var media)
        && media.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase);

    private static ErrorResult Fail(ErrorType type, string code, string message) => new(new Error(type, code, message));
}

public static class DocumentLimits
{
    public const long MaxFileBytes = 1_048_576;

    /// <summary>O arquivo mais 64 KiB de cabeçalhos e delimitadores do multipart.</summary>
    public const long MaxBodyBytes = MaxFileBytes + 65_536;
}

/// <summary>O corpo da resposta do envio (201 e 200).</summary>
public sealed record ReceiveDocumentBody(Guid Id, string Type, string AccessKey, bool Created);
