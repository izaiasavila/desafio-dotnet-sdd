using System.Net;

namespace FiscalDocuments.IntegrationTests.Documents;

public sealed class UnknownQueryParameterTests : DocumentsApiTestBase
{
    [TestCase("uf=PE", "uf", "PE")]
    [TestCase("foo=", "foo", "")]
    [TestCase("12345678909=1", "12345678909", "1")]
    [TestCase("type=Nfe&page2=3", "page2", "3")]
    [Property("Requisito", "005/FR-016")]
    [Property("Requisito", "005/SC-004")]
    public async Task A_lista_com_parametro_desconhecido_responde_400_sem_repetir_nome_nem_valor(string query, string name, string value)
    {
        var response = await GetAsync($"/api/documents?{query}", ReadToken);
        var text = await response.Content.ReadAsStringAsync();
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.GetProperty("code").GetString().Should().Be("consulta.parametro_desconhecido");
        text.Should().NotContain($"\"{name}\"");
        text.Should().NotContain($"'{name}'");

        if (value.Length > 1)
        {
            text.Should().NotContain(value);
        }
    }

    [Test]
    [Property("Requisito", "005/FR-016")]
    public async Task Parametro_do_contrato_com_outra_caixa_continua_aceito()
    {
        (await GetAsync("/api/documents?issuerUF=PE&PageSize=5", ReadToken)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Test]
    [Property("Requisito", "005/FR-016")]
    public async Task Sem_token_responde_401_e_sem_o_escopo_403_antes_do_400()
    {
        var anonymous = await Client.GetAsync("/api/documents?uf=PE");
        var forbidden = await GetAsync("/api/documents?uf=PE", WriteToken);

        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Test]
    [Property("Requisito", "005/FR-016")]
    public async Task Parametro_conhecido_com_valor_invalido_continua_com_o_codigo_da_003()
    {
        var response = await GetAsync("/api/documents?page=0", ReadToken);
        var body = await JsonAsync(response);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        body.GetProperty("code").GetString().Should().Be("consulta.parametro_invalido");
    }
}
