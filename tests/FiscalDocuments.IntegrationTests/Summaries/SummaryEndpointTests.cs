using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using FiscalDocuments.IntegrationTests.Infrastructure;
using FiscalDocuments.Tests.Shared;
using Npgsql;

namespace FiscalDocuments.IntegrationTests.Summaries;

public sealed class SummaryEndpointTests
{
    private TestDatabase _database = null!;
    private ApiFactory _factory = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task StartAsync()
    {
        _database = await TestDatabase.CreateAsync();
        _factory = new ApiFactory(_database.ConnectionString);
        _client = _factory.CreateClient();
        await InsertAsync("2026-05-10", "Nfe", "PE", 2, 2300.00m);
        await InsertAsync("2026-05-10", "Cte", "PE", 1, 320.50m);
        await InsertAsync("2026-05-10", "Nfe", "SP", 4, 10m);
        await InsertAsync("2026-06-01", "Nfse", "PE", 1, 99999999999999999999999999.99m);
    }

    [OneTimeTearDown]
    public async Task StopAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _database.DisposeAsync();
    }

    private async Task InsertAsync(string day, string type, string uf, long count, decimal amount)
    {
        await using var connection = new NpgsqlConnection(_database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("INSERT INTO daily_summaries VALUES (@day, @type, @uf, @count, @amount)", connection);
        command.Parameters.AddWithValue("day", DateOnly.Parse(day, System.Globalization.CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("type", type);
        command.Parameters.AddWithValue("uf", uf);
        command.Parameters.AddWithValue("count", count);
        command.Parameters.AddWithValue("amount", amount);
        await command.ExecuteNonQueryAsync();
    }

    private Task<HttpResponseMessage> GetAsync(string query, string? token = "documents:read")
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/summaries" + query);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.WithScopes(token));
        }

        return _client.SendAsync(request);
    }

    [Test]
    [Property("Requisito", "004/FR-011")]
    public async Task O_dia_traz_as_linhas_por_tipo_e_uf_e_o_total()
    {
        var response = await GetAsync("?date=2026-05-10");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = body.RootElement;

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.Private.Should().BeTrue();
        root.GetProperty("date").GetString().Should().Be("2026-05-10");
        root.GetProperty("totalCount").GetInt64().Should().Be(7);
        root.GetProperty("totalAmount").GetDecimal().Should().Be(2630.50m);
        root.GetProperty("items").EnumerateArray()
            .Select(i => (i.GetProperty("type").GetString(), i.GetProperty("issuerUf").GetString(), i.GetProperty("documentCount").GetInt64(), i.GetProperty("totalAmount").GetDecimal()))
            .Should().Equal(("Cte", "PE", 1L, 320.50m), ("Nfe", "PE", 2L, 2300.00m), ("Nfe", "SP", 4L, 10m));
    }

    [Test]
    [Property("Requisito", "004/FR-011")]
    public async Task O_filtro_de_uf_limita_as_linhas_e_o_total()
    {
        using var body = JsonDocument.Parse(await (await GetAsync("?date=2026-05-10&issuerUf=SP")).Content.ReadAsStringAsync());

        body.RootElement.GetProperty("totalCount").GetInt64().Should().Be(4);
        body.RootElement.GetProperty("totalAmount").GetDecimal().Should().Be(10m);
        body.RootElement.GetProperty("items").GetArrayLength().Should().Be(1);
    }

    [TestCase("1990-01-01")]
    [TestCase("2999-12-31")]
    [TestCase("2026-05-11")]
    [Property("Requisito", "004/FR-011")]
    public async Task Dia_sem_documentos_responde_200_com_lista_vazia_e_totais_zero(string date)
    {
        var response = await GetAsync($"?date={date}");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.RootElement.GetProperty("items").GetArrayLength().Should().Be(0);
        body.RootElement.GetProperty("totalCount").GetInt64().Should().Be(0);
        body.RootElement.GetProperty("totalAmount").GetDecimal().Should().Be(0m);
    }

    [Test]
    [Property("Requisito", "004/FR-010")]
    public async Task O_maior_valor_suportado_sai_exato_no_json()
    {
        var text = await (await GetAsync("?date=2026-06-01")).Content.ReadAsStringAsync();

        text.Should().Contain("99999999999999999999999999.99");
    }

    [TestCase("", "date")]
    [TestCase("?date=10-05-2026", "date")]
    [TestCase("?date=2026-02-30", "date")]
    [TestCase("?date=2026-05-10&issuerUf=XX", "issuerUf")]
    [Property("Requisito", "004/FR-012")]
    public async Task Parametro_invalido_responde_400_sem_citar_o_valor(string query, string parameter)
    {
        var response = await GetAsync(query);
        var text = await response.Content.ReadAsStringAsync();
        using var body = JsonDocument.Parse(text);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.RootElement.GetProperty("code").GetString().Should().Be("consulta.parametro_invalido");
        body.RootElement.GetProperty("errors").TryGetProperty(parameter, out _).Should().BeTrue();
        text.Should().NotContain("10-05-2026").And.NotContain("2026-02-30");
    }

    [Test]
    [Property("Requisito", "004/FR-012")]
    public async Task Sem_token_responde_401_e_sem_o_escopo_403()
    {
        (await GetAsync("?date=2026-05-10", token: null)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await GetAsync("?date=2026-05-10", token: "documents:write")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    [Property("Requisito", "004/FR-011")]
    public async Task O_resumo_nao_traz_dado_pessoal()
    {
        var text = await (await GetAsync("?date=2026-05-10")).Content.ReadAsStringAsync();

        text.Should().NotContain(SampleData.IssuerCpf).And.NotContain(SampleData.IssuerCnpj).And.NotContain("accessKey");
    }
}
