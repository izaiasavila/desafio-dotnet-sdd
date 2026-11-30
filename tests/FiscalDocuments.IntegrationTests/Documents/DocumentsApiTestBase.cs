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
