using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FiscalDocuments.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Documents;

/// <summary>Base dos testes de envio: monta o multipart, manda o token certo e lê o banco.</summary>
public abstract class DocumentsApiTestBase : ApiTestBase
{
    protected static string WriteToken { get; } = TestTokens.WithScopes("documents:write");

    protected static string ReadToken { get; } = TestTokens.WithScopes("documents:read");

    protected static string XmlToken { get; } = TestTokens.WithScopes("documents:xml");

    protected static string DeleteToken { get; } = TestTokens.WithScopes("documents:delete");

    protected static string AllToken { get; } = TestTokens.WithScopes("documents:read", "documents:write", "documents:delete", "documents:xml");

    protected override void ConfigureServices(IServiceCollection services)
    {
    }

    protected static MultipartFormDataContent Multipart(string xml, string fieldName = "file") => Multipart(Encoding.UTF8.GetBytes(xml), fieldName);

    protected static MultipartFormDataContent Multipart(byte[] bytes, string fieldName = "file")
    {
        var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/xml");
        content.Add(file, fieldName, "documento.xml");

        return content;
    }

    protected Task<HttpResponseMessage> UploadAsync(string xml, string? token = null) =>
        SendAsync(Multipart(xml), token ?? WriteToken);

    protected async Task<HttpResponseMessage> SendAsync(HttpContent content, string? token, HttpClient? client = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/documents") { Content = content };

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await (client ?? Client).SendAsync(request);
    }

    protected Task<HttpResponseMessage> GetAsync(string url, string? token = null, HttpClient? client = null) =>
        RequestAsync(HttpMethod.Get, url, token ?? AllToken, content: null, ifMatch: null, client);

    protected Task<HttpResponseMessage> PatchAsync(Guid id, string status, string? ifMatch, string? token = null, HttpClient? client = null) =>
        RequestAsync(HttpMethod.Patch, $"/api/documents/{id}", token ?? AllToken, JsonBody($"{{\"status\":\"{status}\"}}"), ifMatch, client);

    protected Task<HttpResponseMessage> PatchRawAsync(Guid id, string body, string? ifMatch, string? token = null) =>
        RequestAsync(HttpMethod.Patch, $"/api/documents/{id}", token ?? AllToken, JsonBody(body), ifMatch, client: null);

    protected Task<HttpResponseMessage> DeleteAsync(Guid id, string? ifMatch = null, string? token = null, HttpClient? client = null) =>
        RequestAsync(HttpMethod.Delete, $"/api/documents/{id}", token ?? AllToken, content: null, ifMatch, client);

    protected static StringContent JsonBody(string json) => new(json, Encoding.UTF8, "application/json");

    protected static string? ETagOf(HttpResponseMessage response) => response.Headers.ETag?.ToString();

    protected async Task<HttpResponseMessage> RequestAsync(HttpMethod method, string url, string? token, HttpContent? content, string? ifMatch, HttpClient? client)
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (ifMatch is not null)
        {
            request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        }

        return await (client ?? Client).SendAsync(request);
    }

    protected async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }

    protected static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement.Clone();

    protected async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (T)(await command.ExecuteScalarAsync())!;
    }

    protected Task<long> CountAsync(string table) => ScalarAsync<long>($"SELECT count(*) FROM {table}");

    protected async Task ClearAsync()
    {
        await using var connection = new NpgsqlConnection(Database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("TRUNCATE document_contents, outbox_messages, documents CASCADE", connection);
        await command.ExecuteNonQueryAsync();
    }
}
